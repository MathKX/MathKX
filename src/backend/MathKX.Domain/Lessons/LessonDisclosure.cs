using System.Globalization;
using System.Text.RegularExpressions;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Lessons;

public enum DisclosureSource
{
    None,
    Expression,
    Visual,
}

public sealed record DisclosureDecision(bool Discloses, DisclosureSource Where)
{
    public static DisclosureDecision No { get; } = new(false, DisclosureSource.None);
}

/// <summary>
/// Does a lesson show this question's answer? DL-026 (2) as the prototype's lessonDisclosure settled it for
/// addition (specs/003 contracts/disclosure.md). Only the decision leaves the service, never the sum.
/// </summary>
public static partial class LessonDisclosure
{
    /// <summary>Visual types that step to the total for their values; the ten-frame explorer is never one.</summary>
    private static readonly HashSet<string> WorkedVisuals = new(StringComparer.Ordinal) { "make-ten", "groups" };

    public static DisclosureDecision For(LessonFacts facts, Instance instance)
    {
        if (instance.Form == QuestionForms.UnknownAddend)
        {
            return ForEquation(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.UnknownFactor)
        {
            return ForProduct(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.TwoStep && instance.C is int c)
        {
            return ForTwoStep(facts, instance.A, c, instance.B);
        }

        if (instance.Form == QuestionForms.SignedEquation && instance.C is int addend)
        {
            return ForSignedEquation(facts, instance.A, addend, instance.B);
        }

        if (instance.Form == QuestionForms.CuboidVolume && instance.C is int boxHeight && Cuboid.Supports(instance.A, instance.B, boxHeight))
        {
            // specs/034 FR-005: a visual of a box with the same three sides, whichever way it stands.
            int[] asked = [.. new[] { instance.A, instance.B, boxHeight }.Order()];
            // Or of as many combinations of three kinds of things (specs/084).
            var shown = facts.Visuals.Any(v => ThreeMultiplied(v)?.SequenceEqual(asked) == true);
            return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.CuboidSurface && instance.C is int surfaceHeight && CuboidSurface.Supports(instance.A, instance.B, surfaceHeight))
        {
            // specs/035 FR-005: a visual of the surface of a box with the same three sides, whichever way it stands.
            int[] asked = [.. new[] { instance.A, instance.B, surfaceHeight }.Order()];
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.CuboidSurface
                && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
                && CuboidSurface.Supports(va, vb, vc) && new[] { va, vb, vc }.Order().SequenceEqual(asked));
            return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.BoxHeight && instance.C is int bottomWidth && BoxHeight.Supports(instance.A, instance.B, bottomWidth))
        {
            // specs/042 FR-005: a visual of the same box, whichever way it stands, as a box-height or cuboid-volume
            // visual; or the volume divided by the bottom layer, written with its result, as 60 : 15 = 4, or with the layer
            // as its two sides multiplied, either way round, as 60 : (5 · 3) = 4 (PR 123 review).
            var (volume, length) = (instance.A, instance.B);
            var layer = BoxHeight.Base(length, bottomWidth);
            var high = BoxHeight.Answer(volume, length, bottomWidth);
            int[] sides = [.. new[] { length, bottomWidth, high }.Order()];
            bool Same(int p, int q, int r) => new[] { p, q, r }.Order().SequenceEqual(sides);
            var boxed = facts.Visuals.Any(v =>
                v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
                && (v.Type == QuestionForms.CuboidVolume ? Cuboid.Supports(va, vb, vc) && Same(va, vb, vc)
                    : v.Type == QuestionForms.PyramidVolume ? Pyramid.Supports(va, vb, vc) && Same(va, vb, vc) // the box around it (specs/107)
                    : v.Type == QuestionForms.BoxHeight && BoxHeight.Supports(va, vb, vc) && Same(vb, vc, BoxHeight.Answer(va, vb, vc))));
            if (boxed)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            string[] Over(string by) => [Text($"{volume}÷{by}"), Text($"{volume}/{by}"), Text($"\\frac{{{volume}}}{{{by.Trim('(', ')')}}}")];
            string[] divided = [.. Over($"{layer}"), .. Over($"({length}·{bottomWidth})"), .. Over($"({bottomWidth}·{length})")];
            return Written(facts, divided, high)
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.AreaSide && AreaSide.Supports(instance.A, instance.B))
        {
            // specs/041 FR-005: a visual of the same rectangle, whichever of its sides it gives, or the area divided by
            // either side, written with its result, as 24 : 6 = 4 or 24 : 4 = 6. A rectangle with both sides shown, as an
            // area visual or the sides multiplied out, shows the other side as well.
            var squares = facts.Visuals.Any(v => v.Type == QuestionForms.AreaSide
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb > 0 && (vb == instance.B || va / vb == instance.B));
            if (squares)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (area, known) = (instance.A, instance.B);
            var unknown = AreaSide.Answer(area, known);
            var rectangle = ForArea(facts, known, unknown);
            if (rectangle.Discloses)
            {
                return rectangle;
            }

            string[] Divided(int by) => [Text($"{area}÷{by}"), Text($"{area}/{by}"), Text($"\\frac{{{area}}}{{{by}}}")];
            return Written(facts, Divided(known), unknown) || Written(facts, Divided(unknown), known)
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.PerimeterSide && PerimeterSide.Supports(instance.A, instance.B))
        {
            // specs/040 FR-005: a visual of the same rectangle, whichever of its sides it gives, or half the perimeter and
            // then the other side, each written with its result, as 30 : 2 = 15 and 15 − 6 = 9; or the perimeter less both
            // sides given, halved, as (30 − 2 · 6) : 2 = 9. A rectangle worked with its sides the other way round gives
            // the answer too: 15 − 6 = 9 answers 30 cm with a side of 9 cm (PR 121 review).
            var drawn = facts.Visuals.Any(v => v.Type == QuestionForms.PerimeterSide
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && (vb == instance.B || va / 2 - vb == instance.B));
            if (drawn)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (around, given) = (instance.A, instance.B);
            var halfAround = PerimeterSide.Half(around);
            var otherSide = PerimeterSide.Answer(around, given);
            var halfWritten = Written(facts, [Text($"{around}÷2"), Text($"{around}/2"), Text($"\\frac{{{around}}}{{2}}")], halfAround);
            var otherWritten = Written(facts, [Text($"{halfAround}−{given}"), Text($"{halfAround}-{given}")], otherSide)
                || Written(facts, [Text($"{halfAround}−{otherSide}"), Text($"{halfAround}-{otherSide}")], given);
            string[] Halved(int side) =>
            [
                Text($"({around}−2·{side})÷2"), Text($"({around}-2·{side})÷2"), Text($"({around}−2·{side})/2"), Text($"({around}-2·{side})/2"),
                Text($"({around}−{side}−{side})÷2"), Text($"({around}-{side}-{side})÷2"),
                Text($"\\frac{{{around}−2·{side}}}{{2}}"), Text($"\\frac{{{around}-2·{side}}}{{2}}"),
            ];
            var bothWritten = Written(facts, Halved(given), otherSide) || Written(facts, Halved(otherSide), given);
            return (halfWritten && otherWritten) || bothWritten
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.CutPercent && CutPercent.Supports(instance.A, instance.B))
        {
            // specs/047 FR-005: a visual of the same question; the cut as a fraction of the old price, as given or in
            // lowest terms, written with its percentage, as 100/400 = 25 % or 1/4 = 25/100, or found through equal parts
            // of 100 %; the whole calculation with its result, as 100 · 100 : 400 = 25; or the new price as a percentage
            // of the old taken from 100, as 100 − 75 = 25.
            var sameCut = facts.Visuals.Any(v => v.Type == QuestionForms.CutPercent
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            if (sameCut)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (oldPrice, newPrice) = (instance.A, instance.B);
            var cutKr = CutPercent.Cut(oldPrice, newPrice);
            var cutShare = CutPercent.Answer(oldPrice, newPrice);
            foreach (var decision in new[] { ForPercentage(facts, cutKr, oldPrice), ForPercentage(facts, CutPercent.Top(oldPrice, newPrice), CutPercent.Bottom(oldPrice, newPrice)) })
            {
                if (decision.Discloses)
                {
                    return decision;
                }
            }

            string[] cutHundredfold =
            [
                Text($"{cutKr}·100÷{oldPrice}"), Text($"{cutKr}·100/{oldPrice}"), Text($"100·{cutKr}÷{oldPrice}"), Text($"100·{cutKr}/{oldPrice}"),
                Text($"{cutKr}÷{oldPrice}·100"), Text($"{cutKr}/{oldPrice}·100"),
                Text($"\\frac{{{cutKr}·100}}{{{oldPrice}}}"), Text($"\\frac{{100·{cutKr}}}{{{oldPrice}}}"),
                Text($"\\frac{{{cutKr}}}{{{oldPrice}}}·100"), Text($"100·\\frac{{{cutKr}}}{{{oldPrice}}}"),
                Text($"100-{100 - cutShare}"),
                // The cut written as the subtraction of the prices, not yet computed (PR 129 review).
                Text($"({oldPrice}-{newPrice})·100÷{oldPrice}"), Text($"({oldPrice}-{newPrice})·100/{oldPrice}"),
                Text($"100·({oldPrice}-{newPrice})÷{oldPrice}"), Text($"100·({oldPrice}-{newPrice})/{oldPrice}"),
                Text($"({oldPrice}-{newPrice})÷{oldPrice}·100"), Text($"({oldPrice}-{newPrice})/{oldPrice}·100"),
                Text($"\\frac{{({oldPrice}-{newPrice})·100}}{{{oldPrice}}}"), Text($"\\frac{{100·({oldPrice}-{newPrice})}}{{{oldPrice}}}"),
                Text($"\\frac{{{oldPrice}-{newPrice}}}{{{oldPrice}}}·100"), Text($"100·\\frac{{{oldPrice}-{newPrice}}}{{{oldPrice}}}"),
            ];
            return Written(facts, cutHundredfold, cutShare)
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.RisePercent && RisePercent.Supports(instance.A, instance.B))
        {
            // specs/048 FR-005: a visual of the same question; the rise as a fraction of the old price, as given or in
            // lowest terms, written with its percentage, as 100/400 = 25 % or 1/4 = 25/100, or found through equal parts
            // of 100 %; the whole calculation with its result, as 100 · 100 : 400 = 25, also from both prices, as
            // (500 − 400) · 100 : 400 = 25; or 100 taken from the new price as a percentage of the old, as 125 − 100 = 25.
            var sameRise = facts.Visuals.Any(v => v.Type == QuestionForms.RisePercent
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            if (sameRise)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (oldPrice, newPrice) = (instance.A, instance.B);
            var riseKr = RisePercent.Rise(oldPrice, newPrice);
            var riseShare = RisePercent.Answer(oldPrice, newPrice);
            foreach (var decision in new[] { ForPercentage(facts, riseKr, oldPrice), ForPercentage(facts, RisePercent.Top(oldPrice, newPrice), RisePercent.Bottom(oldPrice, newPrice)) })
            {
                if (decision.Discloses)
                {
                    return decision;
                }
            }

            string[] riseHundredfold =
            [
                Text($"{riseKr}·100÷{oldPrice}"), Text($"{riseKr}·100/{oldPrice}"), Text($"100·{riseKr}÷{oldPrice}"), Text($"100·{riseKr}/{oldPrice}"),
                Text($"{riseKr}÷{oldPrice}·100"), Text($"{riseKr}/{oldPrice}·100"),
                Text($"\\frac{{{riseKr}·100}}{{{oldPrice}}}"), Text($"\\frac{{100·{riseKr}}}{{{oldPrice}}}"),
                Text($"\\frac{{{riseKr}}}{{{oldPrice}}}·100"), Text($"100·\\frac{{{riseKr}}}{{{oldPrice}}}"),
                Text($"{100 + riseShare}-100"),
                // The rise written as the subtraction of the prices, not yet computed.
                Text($"({newPrice}-{oldPrice})·100÷{oldPrice}"), Text($"({newPrice}-{oldPrice})·100/{oldPrice}"),
                Text($"100·({newPrice}-{oldPrice})÷{oldPrice}"), Text($"100·({newPrice}-{oldPrice})/{oldPrice}"),
                Text($"({newPrice}-{oldPrice})÷{oldPrice}·100"), Text($"({newPrice}-{oldPrice})/{oldPrice}·100"),
                Text($"\\frac{{({newPrice}-{oldPrice})·100}}{{{oldPrice}}}"), Text($"\\frac{{100·({newPrice}-{oldPrice})}}{{{oldPrice}}}"),
                Text($"\\frac{{{newPrice}-{oldPrice}}}{{{oldPrice}}}·100"), Text($"100·\\frac{{{newPrice}-{oldPrice}}}{{{oldPrice}}}"),
                // The same fractions with a grouped slash, which renders as the same fraction bar (PR 130 review).
                Text($"{{{newPrice}-{oldPrice}}}/{oldPrice}·100"), Text($"100·{{{newPrice}-{oldPrice}}}/{oldPrice}"),
                Text($"{{({newPrice}-{oldPrice})·100}}/{oldPrice}"), Text($"{{100·({newPrice}-{oldPrice})}}/{oldPrice}"),
                Text($"{{{riseKr}·100}}/{oldPrice}"), Text($"{{100·{riseKr}}}/{oldPrice}"),
            ];
            return Written(facts, riseHundredfold, riseShare)
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.PercentWhole && PercentWhole.Supports(instance.A, instance.B))
        {
            // specs/046 FR-005: a visual of the same question; one part and then all the parts, each written with its
            // result, as 12 : 3 = 4 and 10 · 4 = 40, or, when the pupils are one part, all the parts alone, as
            // 4 · 12 = 48; or the whole calculation with its result, as 12 · 100 : 30 = 40.
            var sameQuestion = facts.Visuals.Any(v => v.Type == QuestionForms.PercentWhole
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            if (sameQuestion)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (riders, share) = (instance.A, instance.B);
            var (ridingParts, allParts, onePart) = (PercentWhole.Top(share), PercentWhole.Bottom(share), PercentWhole.Each(riders, share));
            var allPupils = PercentWhole.Answer(riders, share);
            var decimalPoint = (share / 100m).ToString(CultureInfo.InvariantCulture);
            var decimalComma = decimalPoint.Replace('.', ',');
            var oneWritten = ridingParts == 1 || Written(facts, [Text($"{riders}÷{ridingParts}"), Text($"{riders}/{ridingParts}"), Text($"\\frac{{{riders}}}{{{ridingParts}}}")], onePart);
            var allWritten = Written(facts, [Text($"{allParts}·{onePart}"), Text($"{onePart}·{allParts}")], allPupils);
            string[] hundredfold =
            [
                Text($"{riders}·100÷{share}"), Text($"{riders}·100/{share}"), Text($"100·{riders}÷{share}"), Text($"100·{riders}/{share}"),
                Text($"{riders}÷{share}·100"), Text($"{riders}/{share}·100"),
                Text($"\\frac{{{riders}·100}}{{{share}}}"), Text($"\\frac{{100·{riders}}}{{{share}}}"),
                Text($"\\frac{{{riders}}}{{{share}}}·100"), Text($"100·\\frac{{{riders}}}{{{share}}}"),
                // Divided by the percent itself, with the sign, which Written strips, or as a decimal (PR 128 review).
                Text($"{riders}÷{share}"), Text($"{riders}/{share}"), Text($"\\frac{{{riders}}}{{{share}}}"),
                Text($"{riders}÷{decimalComma}"), Text($"{riders}÷{decimalPoint}"), Text($"{riders}/{decimalComma}"), Text($"{riders}/{decimalPoint}"),
                Text($"\\frac{{{riders}}}{{{decimalComma}}}"), Text($"\\frac{{{riders}}}{{{decimalPoint}}}"),
            ];
            return (oneWritten && allWritten) || Written(facts, hundredfold, allPupils)
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.FindPercent && FindPercent.Supports(instance.A, instance.B))
        {
            // specs/045 FR-005: a visual of the same question; the fraction, as given or in lowest terms, written with its
            // percentage, as 15/60 = 25 % or 1/4 = 25/100, or found through equal parts of 100, as 100 : 4 = 25 and
            // 1 · 25 = 25; or the whole calculation with its result, as 15 · 100 : 60 = 25.
            var sameQuestion = facts.Visuals.Any(v => v.Type == QuestionForms.FindPercent
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            if (sameQuestion)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (cyclists, pupils) = (instance.A, instance.B);
            foreach (var decision in new[] { ForPercentage(facts, cyclists, pupils), ForPercentage(facts, FindPercent.Top(cyclists, pupils), FindPercent.Bottom(cyclists, pupils)) })
            {
                if (decision.Discloses)
                {
                    return decision;
                }
            }

            string[] hundredfold =
            [
                Text($"{cyclists}·100÷{pupils}"), Text($"{cyclists}·100/{pupils}"), Text($"100·{cyclists}÷{pupils}"), Text($"100·{cyclists}/{pupils}"),
                Text($"{cyclists}÷{pupils}·100"), Text($"{cyclists}/{pupils}·100"),
                Text($"\\frac{{{cyclists}·100}}{{{pupils}}}"), Text($"\\frac{{100·{cyclists}}}{{{pupils}}}"),
            ];
            return Written(facts, hundredfold, FindPercent.Answer(cyclists, pupils))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.Probability && Probability.Supports(instance.A, instance.B))
        {
            // specs/057 FR-005: a visual of the same bag; or the red over all the balls added, written with its result, as
            // given or in lowest terms: \frac{3}{3 + 5} = \frac{3}{8}, or 4/(4 + 2) = 2/3. A fraction on its own says nothing
            // of a bag, so it shows no answer.
            var (red, blue) = (instance.A, instance.B);
            var sameBag = facts.Visuals.Any(v => v.Type == QuestionForms.Probability
                && v.Attributes.TryGetValue("a", out var va) && va == red
                && v.Attributes.TryGetValue("b", out var vb) && vb == blue);
            if (sameBag)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (lowestTop, lowestBottom) = Probability.Lowest(red, blue);
            string[] sums = [Text($"{red}+{blue}"), Text($"{blue}+{red}")];
            string[] worked = [.. sums.SelectMany(sum => new[] { $"\\frac{{{red}}}{{{sum}}}", $"{red}/({sum})", $"{red}/{{{sum}}}", $"{red}÷({sum})" })];
            string[] results = [Text($"{red}/{Probability.Total(red, blue)}"), Text($"{lowestTop}/{lowestBottom}")];
            return facts.Expressions.Select(e => e.Normalized.Split('=')).Any(parts => parts.Any(worked.Contains) && parts.Any(results.Contains))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.Markup && Markup.Supports(instance.A, instance.B))
        {
            // specs/044 FR-005: a visual of the same question; or the rise and then the new price, each written with its
            // result, as 400 · 25 : 100 = 100 and 400 + 100 = 500; or the whole new share, as 400 · 125 : 100 = 500 or
            // 125 % · 400 = 500, or \frac{125}{100} · 400 = 500 (PR 125 review).
            var raised = facts.Visuals.Any(v => v.Type == QuestionForms.Markup
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            if (raised)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (oldPrice, raisePercent) = (instance.A, instance.B);
            var rise = Markup.Rise(oldPrice, raisePercent);
            var newPrice = Markup.Answer(oldPrice, raisePercent);
            string[] Share(int share) =>
            [
                Text($"{oldPrice}·{share}÷100"), Text($"{share}·{oldPrice}÷100"), Text($"{oldPrice}·{share}/100"), Text($"{share}·{oldPrice}/100"),
                Text($"{oldPrice}÷100·{share}"), Text($"{oldPrice}/100·{share}"), Text($"{share}/100·{oldPrice}"), Text($"{share}÷100·{oldPrice}"),
                Text($"{share}%·{oldPrice}"), Text($"{oldPrice}·{share}%"), Text($"{share}\\%·{oldPrice}"), Text($"{oldPrice}·{share}\\%"),
            ];
            var riseWritten = Written(facts, Share(raisePercent), rise);
            var sumWritten = Written(facts, [Text($"{oldPrice}+{rise}"), Text($"{rise}+{oldPrice}")], newPrice);
            var wholeWritten = Written(facts, Share(100 + raisePercent), newPrice);
            return (riseWritten && sumWritten) || wholeWritten
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.RepeatedGrowth && instance.C is int growing && RepeatedGrowth.Supports(instance.A, instance.B, growing))
        {
            return ForRepeatedGrowth(facts, instance.A, instance.B, growing);
        }

        if (instance.Form == QuestionForms.GrowthFactor && GrowthFactor.Supports(instance.A, instance.B))
        {
            return ForGrowthFactor(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.FactorOut && FactorOut.Supports(instance.A, instance.B))
        {
            return ForFactorOut(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.ExpandBrackets && instance.C is int inside && ExpandBrackets.Supports(instance.A, instance.B, inside))
        {
            return ForExpandBrackets(facts, instance.A, instance.B, inside);
        }

        if (instance.Form == QuestionForms.EquationPair && instance.C is int firstTotal && instance.D is int secondTotal && EquationPair.Supports(instance.A, instance.B, firstTotal, secondTotal))
        {
            return ForEquationPair(facts, instance.A, instance.B, firstTotal, secondTotal);
        }

        if (instance.Form == QuestionForms.LikeTerms && instance.C is int last && LikeTerms.Supports(instance.A, instance.B, last))
        {
            return ForLikeTerms(facts, instance.A, last);
        }

        if (instance.Form == QuestionForms.StandardForm && instance.C is int sought && StandardForm.Supports(instance.A, instance.B, sought))
        {
            return ForStandardForm(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.PowerRule && instance.C is int secondPower && PowerRule.Supports(instance.A, instance.B, secondPower))
        {
            return ForPowerRule(facts, instance.B, secondPower);
        }

        if (instance.Form == QuestionForms.Combinations && instance.C is int kinds && Combinations.Supports(instance.A, instance.B, kinds))
        {
            return ForCombinations(facts, instance.A, instance.B, kinds);
        }

        if (instance.Form == QuestionForms.SimpleInterest && instance.C is int time && SimpleInterest.Supports(instance.A, instance.B, time))
        {
            return ForInterest(facts, instance.A, instance.B, time);
        }

        if (instance.Form == QuestionForms.MapScale && instance.C is int wanted && MapScale.Supports(instance.A, instance.B, wanted))
        {
            return ForScale(facts, MapScale.PaperLength(instance.A, instance.B, wanted), instance.B);
        }

        // specs/081: the same drive, whichever of its three numbers the question asks for.
        if (instance.Form == QuestionForms.TravelSpeed && TravelSpeed.Supports(instance.A, instance.B))
        {
            return ForDriving(facts, instance.A, TravelSpeed.Answer(instance.A, instance.B), instance.B * DecimalSum.One / 2);
        }

        if (instance.Form == QuestionForms.TravelTime && TravelTime.Supports(instance.A, instance.B))
        {
            return ForDriving(facts, instance.A, instance.B, TravelTime.Answer(instance.A, instance.B));
        }

        if (instance.Form == QuestionForms.Distance && Distance.Supports(instance.A, instance.B))
        {
            // specs/052 FR-005: a visual of the same drive, also of its time (specs/080); or the distance written with its result,
            // as 60 · 3 = 180, 3 · 60 = 180, 60 \times 3 = 180, or 60 + 60 + 60 = 180, or divided by one of the two (specs/080).
            var driven = ForDriving(facts, Distance.Answer(instance.A, instance.B), instance.A, instance.B * DecimalSum.One);
            if (driven.Discloses)
            {
                return driven;
            }

            var (speed, hours) = (instance.A, instance.B);
            string[] drives =
            [
                Text($"{speed}·{hours}"), Text($"{hours}·{speed}"), Text($"{speed}\\times{hours}"), Text($"{hours}\\times{speed}"),
                Text($"{string.Join("+", Enumerable.Repeat(speed, hours))}"),
            ];
            return Written(facts, drives, Distance.Answer(speed, hours))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.Slope && instance.C is int slopeC && instance.D is int slopeD && Slope.Supports(instance.A, instance.B, slopeC, slopeD))
        {
            // specs/053 FR-005: a visual of the same two points, in the same order; or the slope written with its result,
            // as 6 : 3 = 2, 6/3 = 2, \frac{6}{3} = 2, either way round, as -6 : -3 = 2, or the coordinates' differences,
            // (8 - 2) : (4 - 1) = 2.
            var (pa, pb) = (instance.A, instance.B);
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.Slope
                && v.Attributes.TryGetValue("a", out var va) && va == pa && v.Attributes.TryGetValue("b", out var vb) && vb == pb
                && v.Attributes.TryGetValue("c", out var vc) && vc == slopeC && v.Attributes.TryGetValue("d", out var vd) && vd == slopeD);
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (run, rise) = (Slope.Run(pa, slopeC), Slope.Rise(pb, slopeD));
            var differences = new[] { (Text($"{rise}"), Text($"{run}")), (Text($"{-rise}"), Text($"{-run}")), (Text($"({-rise})"), Text($"({-run})")), (Text($"({slopeD}-{pb})"), Text($"({slopeC}-{pa})")), (Text($"({pb}-{slopeD})"), Text($"({pa}-{slopeC})")) };
            var shares = differences.SelectMany(p => new[] { $"{p.Item1}÷{p.Item2}", $"{p.Item1}/{p.Item2}", $"\\frac{{{p.Item1.Trim('(', ')')}}}{{{p.Item2.Trim('(', ')')}}}" }).ToArray();
            return Written(facts, shares, Slope.Answer(pa, pb, slopeC, slopeD))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.Intercept && instance.C is int interceptC && instance.D is int interceptD && Intercept.Supports(instance.A, instance.B, interceptC, interceptD))
        {
            // specs/055 FR-005: a visual of the same two points, in the same order; or the way back to the y axis written
            // with its result, from either point, as 7 - 2 · 3 = 1, 7 - 3 · 2 = 1, or 7 - 6 = 1, and, for a falling line,
            // 1 - 2 · (-3) = 7, 1 + 2 · 3 = 7, or 1 + 6 = 7; with \times as well as · (Codex review).
            var (pa, pb) = (instance.A, instance.B);
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.Intercept
                && v.Attributes.TryGetValue("a", out var va) && va == pa && v.Attributes.TryGetValue("b", out var vb) && vb == pb
                && v.Attributes.TryGetValue("c", out var vc) && vc == interceptC && v.Attributes.TryGetValue("d", out var vd) && vd == interceptD);
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var m = Intercept.Slope(pa, pb, interceptC, interceptD);
            var ways = new List<string>();
            foreach (var (px, py) in new[] { (pa, pb), (interceptC, interceptD) })
            {
                ways.AddRange([Text($"{py}-{px}·{(m < 0 ? $"({m})" : $"{m}")}"), Text($"{py}-{(m < 0 ? $"({m})" : $"{m}")}·{px}"), Text($"{py}-{(m * px < 0 ? $"({m * px})" : $"{m * px}")}")]);
                if (m < 0)
                {
                    ways.AddRange([Text($"{py}+{px}·{-m}"), Text($"{py}+{-m}·{px}"), Text($"{py}+{-m * px}")]);
                }
            }

            ways.AddRange([.. ways.Where(w => w.Contains('·', StringComparison.Ordinal)).Select(w => w.Replace("·", "\\times", StringComparison.Ordinal))]);
            return Written(facts, [.. ways], Intercept.Answer(pa, pb, interceptC, interceptD))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.DataRange && instance.C is int rangeC && instance.D is int rangeD && DataRange.Supports(instance.A, instance.B, rangeC, rangeD))
        {
            // specs/054 FR-005: a visual of the same four numbers, in the same order; or the largest less the smallest written
            // with the result, as 10 - 3 = 7, or 6 - (-4) = 10 and 6 + 4 = 10 when the smallest is below 0; or another visual that writes that.
            var (ra, rb) = (instance.A, instance.B);
            var (low, high) = (DataRange.Low(ra, rb, rangeC, rangeD), DataRange.High(ra, rb, rangeC, rangeD));
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.DataRange
                && v.Attributes.TryGetValue("a", out var va) && va == ra && v.Attributes.TryGetValue("b", out var vb) && vb == rb
                && v.Attributes.TryGetValue("c", out var vc) && vc == rangeC && v.Attributes.TryGetValue("d", out var vd) && vd == rangeD)
                || facts.Visuals.Any(v => (v.Type != QuestionForms.DataRange && Subtracts(v, high, low)) || (low < 0 && (Adds(v, high, -low) || Adds(v, -low, high))));
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            string[] spans = low < 0 ? [Text($"{high}-({low})"), Text($"{high}+{-low}"), Text($"{-low}+{high}")] : [Text($"{high}-{low}")];
            return Written(facts, spans, DataRange.Answer(ra, rb, rangeC, rangeD))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.NumberSequence && instance.C is int sequenceC && instance.D is int sequenceD && NumberSequence.Supports(instance.A, instance.B, sequenceC, sequenceD))
        {
            // specs/058 FR-005: a visual of the same terms and the same term asked for; or the first term and all the steps
            // written with the result, as 4 + 7 * 3 = 25, 4 + (8 - 1) * 3 = 25, or 4 + 21 = 25, and with a minus when it falls.
            var (first, second) = (instance.A, instance.B);
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.NumberSequence
                && v.Attributes.TryGetValue("a", out var va) && va == first && v.Attributes.TryGetValue("b", out var vb) && vb == second
                && v.Attributes.TryGetValue("c", out var vc) && vc == sequenceC && v.Attributes.TryGetValue("d", out var vd) && vd == sequenceD);
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (size, steps, rising) = (NumberSequence.Size(first, second), NumberSequence.Steps(sequenceD), second > first);
            string[] counts = [Text($"{steps}"), Text($"({sequenceD}-1)")];
            string[] walked =
            [
                .. counts.SelectMany(k => new[] { $"{k}·{size}", $"{size}·{k}" }).SelectMany(m => new[] { m, $"({m})" }),
                Text($"{NumberSequence.Moved(first, second, sequenceD)}"),
            ];
            string[] calculations = rising
                ? [.. walked.SelectMany(m => new[] { $"{first}+{m}", $"{m}+{first}" })]
                : [.. walked.Select(m => $"{first}-{m}"), .. counts.SelectMany(k => new[] { $"{first}+{k}·(-{size})", $"{first}+(-{size})·{k}" })];
            return Written(facts, calculations, NumberSequence.Answer(first, second, sequenceD))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.Median && instance.C is int medianC && instance.D is int medianD && Median.Supports(instance.A, instance.B, medianC, medianD))
        {
            // specs/056 FR-005: a visual of the same four numbers, in the same order; or the two in the middle added and
            // halved, written with the result, as (5 + 9) : 2 = 7, (5 + 9)/2 = 7, \frac{5 + 9}{2} = 7, or 14 : 2 = 7; a negative
            // number added may stand in brackets, as (-6 + (-4)) : 2 = -5, the way the help writes it (Codex review).
            var (ra, rb) = (instance.A, instance.B);
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.Median
                && v.Attributes.TryGetValue("a", out var va) && va == ra && v.Attributes.TryGetValue("b", out var vb) && vb == rb
                && v.Attributes.TryGetValue("c", out var vc) && vc == medianC && v.Attributes.TryGetValue("d", out var vd) && vd == medianD);
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (low, high) = Median.Middle(ra, rb, medianC, medianD);
            var signed = (int n) => n < 0 ? new[] { Text($"{n}"), Text($"({n})") } : [Text($"{n}")];
            var sums = new[] { (low, high), (high, low) }.SelectMany(p => signed(p.Item2).Select(second => Text($"{p.Item1}+{second}")));
            string[] halves = [.. sums.SelectMany(sum => new[] { $"({sum})÷2", $"({sum})/2", $"\\frac{{{sum}}}{{2}}" }), Text($"{low + high}÷2"), Text($"{low + high}/2")];
            return Written(facts, halves, Median.Answer(ra, rb, medianC, medianD))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.Discount && Discount.Supports(instance.A, instance.B))
        {
            // specs/039 FR-005: a visual of the same question, or the cut and then the new price, each written with its
            // result, as 400 · 25 : 100 = 100 and 400 − 100 = 300; or the part kept, as 400 · 75 : 100 = 300 or
            // 75 % · 400 = 300.
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.Discount
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var (price, percent) = (instance.A, instance.B);
            var cut = Discount.Cut(price, percent);
            var now = Discount.Answer(price, percent);
            string[] Of(int share) =>
            [
                Text($"{price}·{share}÷100"), Text($"{share}·{price}÷100"), Text($"{price}·{share}/100"), Text($"{share}·{price}/100"),
                Text($"{price}÷100·{share}"), Text($"{price}/100·{share}"),
                Text($"{share}%·{price}"), Text($"{price}·{share}%"), Text($"{share}\\%·{price}"), Text($"{price}·{share}\\%"),
            ];
            var cutWritten = Written(facts, Of(percent), cut);
            var newWritten = Written(facts, [Text($"{price}−{cut}"), Text($"{price}-{cut}")], now);
            var keptWritten = Written(facts, Of(100 - percent), now);
            return (cutWritten && (newWritten || cut == now)) || keptWritten
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.RatioShare && instance.C is int ratioWhole && RatioShare.Supports(instance.A, instance.B, ratioWhole))
        {
            // specs/038 FR-005: a visual of the same question, or one part and then Ada's share, each written with its
            // result, as 30 : 5 = 6 (or \frac{30}{5} = 6) and 2 · 6 = 12.
            // The same share of the draws from a bag is the same working (specs/101).
            var shown = facts.Visuals.Any(v => (Attribute(v, "a"), Attribute(v, "b"), Attribute(v, "c")) is var (va, vb, vc) && vc == ratioWhole && (v.Type == QuestionForms.RatioShare
                ? (va, vb) == (instance.A, instance.B)
                : v.Type == QuestionForms.ExpectedCount && ExpectedCount.Supports(va, vb, vc)
                    && (va * instance.B == vb * instance.A || (instance.A == 1 && va + vb == 1 + instance.B)))); // one part is all of Ada's (PR 184 review)
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            var ratioParts = instance.A + instance.B;
            var ratioPart = ratioWhole / ratioParts;
            var ratioShare = (long)instance.A * ratioPart;
            var partWritten = Written(facts, [Text($"{ratioWhole}÷{ratioParts}"), Text($"{ratioWhole}/{ratioParts}"), Text($"{ratioWhole}÷({instance.A}+{instance.B})")], ratioPart);
            var shareWritten = instance.A == 1 || Written(facts, [Text($"{instance.A}·{ratioPart}"), Text($"{ratioPart}·{instance.A}")], ratioShare);
            return partWritten && shareWritten
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.UnitRate && instance.C is int rateAsked && UnitRate.Supports(instance.A, instance.B, rateAsked))
        {
            // specs/037 FR-005: a visual of the same question, or the price of one and then the price asked about, each
            // written with its result, as 12 : 3 = 4 and 5 · 4 = 20.
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.UnitRate
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B
                && v.Attributes.TryGetValue("c", out var vc) && vc == rateAsked);
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            // The price of one may be written as a fraction, \frac{12}{3} = 4, which reads 12/3 (PR 118 review).
            var each = instance.B / instance.A;
            var asFraction = Written(facts, [Text($"{instance.B}/{instance.A}")], each)
                && Written(facts, [Text($"{rateAsked}·{each}"), Text($"{each}·{rateAsked}")], (long)rateAsked * each);
            return Calculated(facts, rateAsked, instance.A, instance.B) || asFraction
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.TriangleArea && TriangleArea.Supports(instance.A, instance.B))
        {
            return ForTriangle(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.ParallelogramArea && ParallelogramArea.Supports(instance.A, instance.B))
        {
            return ForParallelogram(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.CylinderVolume && instance.C is int tall && Cylinder.Supports(instance.A, instance.B, tall))
        {
            return ForCylinder(facts, Cylinder.Radius(instance.A, tall), instance.B);
        }

        if (instance.Form == QuestionForms.CircleArea && CircleArea.Supports(instance.A, instance.B))
        {
            return ForCircleArea(facts, CircleArea.Radius(instance.A, instance.B));
        }

        // specs/078: 3.14 · d and the circumference written equal, or the circumference divided, give the diameter too, and its radius.
        if (instance.Form == QuestionForms.CircleDiameter && CircleMeasure.Supports(instance.A, instance.B))
        {
            return ForCircumference(facts, CircleMeasure.Across(instance.A));
        }

        if (instance.Form == QuestionForms.CircleCircumference && CircleCircumference.Supports(instance.A, instance.B))
        {
            return ForCircumference(facts, CircleCircumference.Across(instance.A, instance.B));
        }

        if (instance.Form == QuestionForms.TrapezoidArea && instance.C is int trapezoidHeight && TrapezoidArea.Supports(instance.A, instance.B, trapezoidHeight))
        {
            return ForTrapezoid(facts, instance.A, instance.B, trapezoidHeight);
        }

        if (instance.Form == QuestionForms.Substitution && instance.C is int substitutedValue && Substitution.Supports(instance.A, instance.B, substitutedValue))
        {
            return ForSubstitution(facts, instance.A, instance.B, substitutedValue);
        }

        if (instance.Form == QuestionForms.Mean && instance.C is int meanThird && Mean.Supports(instance.A, instance.B, meanThird))
        {
            // specs/033 FR-005: a visual of the same three numbers, in any order.
            int[] asked = [.. new[] { instance.A, instance.B, meanThird }.Order()];
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.Mean
                && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
                && Mean.Supports(va, vb, vc) && new[] { va, vb, vc }.Order().SequenceEqual(asked));
            return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.MeanMissing && instance.C is int givenSecond && MeanMissing.Supports(instance.A, instance.B, givenSecond))
        {
            // specs/043 FR-005: a mean-missing or mean visual of the same three numbers, in any order, whichever of them it
            // leaves out (PR 124 review); or the total less the two given, written with its result, as 18 − 3 − 5 = 10,
            // 18 − 8 = 10, or 18 − (3 + 5) = 10, the total written as 18 or 3 · 6.
            var (missingMean, givenFirst) = (instance.A, instance.B);
            var missingTotal = MeanMissing.Total(missingMean);
            var missingKnown = MeanMissing.Known(givenFirst, givenSecond);
            var missingThird = MeanMissing.Answer(missingMean, givenFirst, givenSecond);
            int[] all = [.. new[] { givenFirst, givenSecond, missingThird }.Order()];
            var shown = facts.Visuals.Any(v =>
                v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
                && (v.Type == QuestionForms.MeanMissing ? MeanMissing.Supports(va, vb, vc) && new[] { vb, vc, MeanMissing.Answer(va, vb, vc) }.Order().SequenceEqual(all)
                    : v.Type == QuestionForms.Mean && Mean.Supports(va, vb, vc) && new[] { va, vb, vc }.Order().SequenceEqual(all)));
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            string[] less =
            [
                Text($"{missingTotal}-{givenFirst}-{givenSecond}"), Text($"{missingTotal}-{givenSecond}-{givenFirst}"),
                Text($"{missingTotal}-{missingKnown}"), Text($"{missingTotal}-({givenFirst}+{givenSecond})"), Text($"{missingTotal}-({givenSecond}+{givenFirst})"),
                Text($"3·{missingMean}-{givenFirst}-{givenSecond}"), Text($"3·{missingMean}-{givenSecond}-{givenFirst}"), Text($"3·{missingMean}-{missingKnown}"),
                Text($"3·{missingMean}-({givenFirst}+{givenSecond})"), Text($"3·{missingMean}-({givenSecond}+{givenFirst})"),
            ];
            return Written(facts, less, missingThird)
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.MissingAngle && instance.C is int figure && Angles.Supports(instance.A, instance.B, figure))
        {
            // specs/032 FR-005: a visual of the same figure with the same angles, whichever of them it asks for.
            var asked = AngleSet(instance.A, instance.B, figure);
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.MissingAngle
                && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
                && vc == figure && Angles.Supports(va, vb, vc) && AngleSet(va, vb, vc).SequenceEqual(asked))
                || facts.Visuals.Any(v => v.Type == QuestionForms.PolygonAngles && Difference(v) == (Angles.Total(figure), instance.A + instance.B)); // specs/102
            return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.MassUnit && instance.C is int massUnit && MassUnits.Supports(instance.A, instance.B, massUnit))
        {
            // specs/031 FR-005: as for lengths, a visual of the same two masses, either way round.
            var asked = new HashSet<(int, int)> { (instance.A, instance.B), (MassUnits.Answer(instance.A, instance.B, massUnit), massUnit) };
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.MassUnit
                && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
                && MassUnits.Supports(va, vb, vc) && asked.SetEquals([(va, vb), (MassUnits.Answer(va, vb, vc), vc)]));
            return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.VolumeUnit && instance.C is int volumeUnit && VolumeUnits.Supports(instance.A, instance.B, volumeUnit))
        {
            // specs/030 FR-005: as for lengths, a visual of the same two volumes, either way round.
            var asked = new HashSet<(int, int)> { (instance.A, instance.B), (VolumeUnits.Answer(instance.A, instance.B, volumeUnit), volumeUnit) };
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.VolumeUnit
                && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
                && VolumeUnits.Supports(va, vb, vc) && asked.SetEquals([(va, vb), (VolumeUnits.Answer(va, vb, vc), vc)]));
            return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.TimeUnit && instance.C is int timeUnit && TimeUnits.Supports(instance.A, instance.B, timeUnit))
        {
            return ForTime(facts, instance.A, instance.B, timeUnit);
        }

        if (instance.Form == QuestionForms.LengthUnit && instance.C is int unit && LengthUnits.Supports(instance.A, instance.B, unit))
        {
            return ForLength(facts, instance.A, instance.B, unit);
        }

        if (instance.Form == QuestionForms.PlaceValue)
        {
            // specs/027 FR-005: a visual of the same number and place, or the number written out by its places, as
            // 347 = 300 + 40 + 7, which shows what each digit is worth.
            var shown = facts.Visuals.Any(v => v.Type == QuestionForms.PlaceValue
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            // The number alone on one side and a sum with the answer among its terms on the other, either way round, so
            // 300 + 40 + 7 = 347 counts and 300 = 150 + 150 does not for the 3 in 300 (PR 108 review).
            var expanded = PlaceValue.Answer(instance.A, instance.B).ToString(CultureInfo.InvariantCulture);
            var number = instance.A.ToString(CultureInfo.InvariantCulture);
            bool TakenApart(string expression)
            {
                var sides = expression.Split('=');
                return sides.Length == 2
                    && ((sides[0] == number && sides[1].Split('+').Contains(expanded)) || (sides[1] == number && sides[0].Split('+').Contains(expanded)));
            }

            return facts.Expressions.Any(e => TakenApart(e.Normalized))
                ? new DisclosureDecision(true, DisclosureSource.Expression)
                : DisclosureDecision.No;
        }

        if (instance.Form is QuestionForms.Round or QuestionForms.DecimalRound)
        {
            // specs/026 FR-005, specs/069 FR-005: rounding is written in words, which the gate does not read, so only a visual of the same
            // question shows the answer.
            var shown = facts.Visuals.Any(v => v.Type == instance.Form
                && v.Attributes.TryGetValue("a", out var va) && va == instance.A
                && v.Attributes.TryGetValue("b", out var vb) && vb == instance.B);
            return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (CommonFactors.IsForm(instance.Form))
        {
            return ForCommon(facts, instance.Form, instance.A, instance.B);
        }

        if (OrderOfOperations.IsForm(instance.Form) && instance.C is int third)
        {
            return ForOrder(facts, instance.Form, instance.A, instance.B, third);
        }

        if (instance.Form == QuestionForms.BothSides && instance.C is int added && instance.D is int right)
        {
            return ForBothSides(facts, instance.A, added, right, instance.B);
        }

        if (instance.Form == QuestionForms.MissingPart)
        {
            return ForMissingPart(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.TwoDigitSum && TwoDigitSum.Supports(instance.A, instance.B))
        {
            return ForTwoDigitSum(facts, instance.A, instance.B);
        }

        if ((instance.Form == QuestionForms.TakeAway && TakeAway.Supports(instance.A, instance.B)) || (instance.Form == QuestionForms.TwoDigitDifference && TwoDigitDifference.Supports(instance.A, instance.B)))
        {
            return ForDifference(facts, instance.A, instance.B);
        }

        if (instance.Form is QuestionForms.IntegerSum or QuestionForms.IntegerDifference)
        {
            return ForIntegers(facts, instance.A, instance.B, instance.Form == QuestionForms.IntegerDifference);
        }

        // With a fraction explorer the learner can make every picture of this kind, and read its fraction (specs/016 FR-007).
        if (instance.Form is QuestionForms.FractionPart or QuestionForms.FractionPoint)
        {
            return facts.Visuals.Any(v => v.Type == "fraction-explorer") && FractionFigure.Supports(instance.B)
                ? new DisclosureDecision(true, DisclosureSource.Visual)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.EqualFraction && instance.C is int parts)
        {
            return ForEqualFraction(facts, instance.A, instance.B, parts);
        }

        if (instance.Form is QuestionForms.FractionSum or QuestionForms.FractionDifference && instance.C is int denominator)
        {
            return ForFractions(facts, instance.A, instance.B, denominator, instance.Form == QuestionForms.FractionDifference);
        }

        if (QuestionForms.IsUnlike(instance.Form) && instance.C is int top && instance.D is int bottom)
        {
            return ForUnlikeFractions(facts, instance.A, instance.B, top, bottom, instance.Form == QuestionForms.UnlikeFractionDifference);
        }

        if (instance.Form == QuestionForms.FractionQuotient && instance.C is int over && instance.D is int under)
        {
            return ForFractionQuotient(facts, instance.A, instance.B, over, under);
        }

        if (instance.Form is QuestionForms.DecimalSum or QuestionForms.DecimalDifference or QuestionForms.DecimalProduct or QuestionForms.DecimalQuotient or QuestionForms.DecimalShift or QuestionForms.PlaceQuotient)
        {
            return ForDecimals(facts, instance.Form, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.MixedFraction && instance.C is int mixedParts && MixedFraction.Supports(instance.A, instance.B, mixedParts))
        {
            return ForMixedFraction(facts, instance.A, instance.B, mixedParts);
        }

        if (instance.Form == QuestionForms.WholeByFraction && instance.C is int pieces && WholeByFraction.Supports(instance.A, instance.B, pieces))
        {
            return ForWholeByFraction(facts, instance.A, instance.B, pieces);
        }

        if (instance.Form == QuestionForms.FractionShare && instance.C is int among && FractionShare.Supports(instance.A, instance.B, among))
        {
            return ForFractionShare(facts, instance.A, instance.B, among);
        }

        if (instance.Form == QuestionForms.FractionTimes && instance.C is int timesParts && FractionTimes.Supports(instance.A, instance.B, timesParts))
        {
            return ForFractionTimes(facts, instance.A, instance.B, timesParts);
        }

        if (instance.Form == QuestionForms.SimplifyFraction && SimplifyFraction.Supports(instance.A, instance.B))
        {
            return ForSimplifyFraction(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.AreaUnit && instance.C is int areaUnit && AreaUnits.Supports(instance.A, instance.B, areaUnit))
        {
            // 3 · 10 000 = 30 000, also as 3 · 10⁴, the division back, or either with the side twice, 3 · 100 · 100; or a visual of the same two areas,
            // either way round (specs/106).
            var (large, small) = AreaUnits.Both(instance.A, instance.B, areaUnit);
            var (side, squares) = (LengthUnits.Factor(instance.B, areaUnit), AreaUnits.Squares(instance.B, areaUnit));
            var areas = facts with { Expressions = [.. facts.Expressions.Select(e => new LessonExpression(Thousands().Replace(PowersOfTen(Raised(e.Source)), string.Empty)))] };
            if (WritesProduct(areas, large, squares)
                || WritesProduct(areas, small, 1m / squares) // 30 000 · 10⁻⁴ = 3 (PR 190 review)
                || WritesCalculation(areas, small, numbers => numbers.Contains(large) && numbers.Count(n => n == side) == 2)
                || WritesCalculation(areas, large, numbers => numbers.Contains(small) && (numbers.Count(n => n == side) == 2 || numbers.Count(n => n == 1m / side) == 2)))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }

            var units = (Math.Max(instance.B, areaUnit), Math.Min(instance.B, areaUnit));
            return facts.Visuals.Any(v => AreaUnitOf(v) is var (from, to, one, other) && (Math.Max(from, to), Math.Min(from, to)) == units && (one, other) == (large, small))
                ? new DisclosureDecision(true, DisclosureSource.Visual)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.PyramidVolume && instance.C is int apexHeight && Pyramid.Supports(instance.A, instance.B, apexHeight))
        {
            // 6 · 4 · 9 : 3 = 72 in any order, with any of it worked out before; or a visual that writes the last calculation, as that of a
            // pyramid whose box is as large does (specs/107).
            var (boxed, volume) = (Pyramid.Box(instance.A, instance.B, apexHeight), Pyramid.Answer(instance.A, instance.B, apexHeight));
            var volumes = facts with { Expressions = [.. facts.Expressions.Select(e => new LessonExpression(PowersOut(Thousands().Replace(e.Source, string.Empty))))] };
            if (WritesCalculation(volumes, volume, numbers => Pyramid.Worked(instance.A, instance.B, apexHeight, numbers)))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }

            DisclosureDecision[] ways =
            [
                ForQuotient(facts, boxed, 3),
                ForShare(facts, 1, 3, boxed),
                .. Pyramid.LastProducts(instance.A, instance.B, apexHeight).Select(p => ForTimes(facts, p.One, p.Other)),
            ];
            return ways.FirstOrDefault(way => way.Discloses) ?? DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.LineZero && LineZero.Supports(instance.A, instance.B))
        {
            // The equation ax + b = 0 solved, in writing or by a visual (specs/104).
            return ForSignedEquation(facts, instance.A, instance.B, 0);
        }

        if (instance.Form == QuestionForms.SpeedUnit && SpeedUnit.Supports(instance.A, instance.B))
        {
            // The two speeds with 3.6; the last line of the working, 18 000 : 1000 or 90 000 : 3600; the whole way on one line, from
            // either speed to the other; or a visual that works out either of them (specs/103).
            var (perSecond, perHour) = SpeedUnit.Both(instance.A, instance.B);
            // Three digits after a space are thousands here, and not the top of a mixed number: 90 000/3600 (PR 186 review).
            var speeds = facts with { Expressions = [.. facts.Expressions.Select(e => new LessonExpression(Thousands().Replace(e.Source, string.Empty)))] };
            var metres = SpeedUnit.Metres(instance.A, instance.B);
            DisclosureDecision[] decimals =
            [
                ForDecimals(speeds, QuestionForms.DecimalProduct, (int)(perSecond * DecimalSum.One), (int)(SpeedUnit.Factor * DecimalSum.One)),
                ForDecimals(speeds, QuestionForms.DecimalQuotient, (int)(perHour * DecimalSum.One), (int)(SpeedUnit.Factor * DecimalSum.One)),
            ];
            if (WritesProduct(speeds, perSecond, SpeedUnit.Factor)
                || (instance.B == SpeedUnit.ToMetres && (WritesProduct(speeds, perSecond, SpeedUnit.Seconds) || WritesCalculation(speeds, perSecond, numbers => numbers.Contains(metres) && numbers.Count(n => n == 60) == 2)))
                || (instance.B == SpeedUnit.ToKilometres && WritesCalculation(speeds, perHour, numbers => numbers.Contains(metres) && numbers.Contains(1000)))
                || WritesCalculation(speeds, perHour, numbers => numbers.Contains(perSecond) && numbers.Contains(1000))
                || WritesCalculation(speeds, perSecond, numbers => numbers.Contains(perHour) && numbers.Contains(1000))
                || decimals.Any(d => d.Where == DisclosureSource.Expression))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }

            return facts.Visuals.Any(v => v.Type == QuestionForms.SpeedUnit && SpeedUnit.Supports(Attribute(v, "a"), Attribute(v, "b")) && SpeedUnit.Both(Attribute(v, "a"), Attribute(v, "b")) == (perSecond, perHour))
                || decimals.Any(d => d.Discloses)
                || (instance.B == SpeedUnit.ToKilometres && metres % 1000 == 0 && ForLength(facts, metres, 1000, 1_000_000).Discloses) // the last line, 18 000 m = 18 km
                ? new DisclosureDecision(true, DisclosureSource.Visual)
                : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.PolygonAngles && PolygonAngles.Supports(instance.A, instance.B))
        {
            // The last calculation, also with the number of triangles worked out in it or each known angle on its own; or a visual that ends
            // on it, and for the sum any visual of a polygon with as many sides (specs/102).
            var (sides, known) = (instance.A, instance.B);
            var (triangles, sum, angle) = (PolygonAngles.Triangles(sides), PolygonAngles.Sum(sides), PolygonAngles.Answer(sides, known));
            var plain = facts with { Expressions = [.. facts.Expressions.Select(e => new LessonExpression(LessonFacts.Normalize(e.Source).Replace($"({sides}-2)", Text($"{triangles}"), StringComparison.Ordinal)))] };
            // The triangles times 180 in a longer calculation, as 2 · 180 - (100 + 80 + 110), are what all the angles make (PR 185 review).
            var product = $"(?:{triangles}·180|180·{triangles})";
            string Totalled(string text) => Regex.Replace(text, $@"(?<![0-9·÷/.,^])(?:\({product}\)|{product})(?![0-9·÷/.,^])", Text($"{sum}"), RegexOptions.CultureInvariant);
            if (facts.Visuals.Any(v => v.Type == QuestionForms.PolygonAngles && Attribute(v, "a") == sides && PolygonAngles.Supports(sides, Attribute(v, "b")) && (known == PolygonAngles.AskSum || Attribute(v, "b") == known)))
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            // 360 - 100 - 80 - 110 = 70, 360 - (100 + 80 + 110) = 70, or 100 + 80 + 110 + 70 = 360, with every angle in it.
            bool EachAngle(string[] parts) =>
                (parts.Contains(Text($"{angle}"), StringComparer.Ordinal) && parts.Any(p => TakenAway().Match(p) is { Success: true } m && m.Groups[1].Value == Text($"{sum}")
                    && Terms(m.Groups[2].Value + m.Groups[3].Value) is var taken && taken.Length == sides - 1 && taken.Sum() == known))
                || (parts.Contains(Text($"{sum}"), StringComparer.Ordinal) && parts.Any(p => Added().IsMatch(p) && Terms(p) is var all && all.Length == sides && all.Contains(angle) && all.Sum() == sum));
            static int[] Terms(string part) => [.. part.Split(['+', '-'], StringSplitOptions.RemoveEmptyEntries).Select(n => int.Parse(n, CultureInfo.InvariantCulture))];
            var shown = known switch
            {
                PolygonAngles.AskSum => false,
                PolygonAngles.AskEach => WritesCalculation(plain, angle, numbers => numbers.Length > 2 && numbers.Contains(180) && numbers.Contains(triangles) && numbers.Contains(sides)),
                _ => Written(plain, [Text($"{sum}-{known}"), Text($"{triangles}·180-{known}"), Text($"180·{triangles}-{known}")], angle)
                    || Written(plain, [Text($"{known}+{angle}"), Text($"{angle}+{known}")], sum)
                    || plain.Expressions.Any(e => EachAngle(Totalled(e.Normalized).Split('='))),
            };
            if (shown)
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }

            return known switch
            {
                PolygonAngles.AskSum => ForTimes(plain, triangles, 180),
                PolygonAngles.AskEach => ForQuotient(plain, sum, sides),
                _ => facts.Visuals.Any(v => Subtracts(v, sum, known)) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No,
            };
        }

        if (instance.Form == QuestionForms.ExpectedCount && instance.C is int expectedDraws && ExpectedCount.Supports(instance.A, instance.B, expectedDraws))
        {
            // The red share of the draws, as it stands or in lowest terms, or the last calculation of the help (specs/101).
            var (red, balls) = (instance.A, instance.A + instance.B);
            var (lowestRed, lowestBalls) = Probability.Lowest(red, instance.B);
            var expectedRed = ExpectedCount.Answer(red, instance.B, expectedDraws);
            // A fraction of the draws and another equal to it, as 4/10 = 40/100, are the share and the answer (PR 184 review).
            var asked = (Top: (decimal)expectedRed, Bottom: (decimal)expectedDraws);
            bool SameShare((decimal Top, decimal Bottom)? side) => side is var (top, bottom) && side != asked && bottom != 0 && top * expectedDraws == expectedRed * bottom;
            // The draws times that share, whichever way it is written: 50 · 3 : (3 + 2), but not 5 · 300 : 50.
            bool OfTheDraws(string side) => Factored(side) is var (value, over) && over.Length > 0 && over.Contains(expectedDraws) && Math.Round(value, 6) == expectedRed;
            if (facts.Expressions.Select(e => e.Normalized.Replace('÷', '/').Split('=')).Select(sides => sides.Select(FractionParts).ToArray()).Any(sides => sides.Contains(asked) && sides.Any(SameShare))
                || Written(facts, [.. new[] { (red, balls), (lowestRed, lowestBalls) }.SelectMany(s => new[] { Text($"{s.Item1 * expectedDraws}÷{s.Item2}"), Text($"{s.Item1 * expectedDraws}/{s.Item2}") })], expectedRed)
                || facts.Expressions.Select(e => Bracketed(e.Source).Split('=')).Any(sides => sides.Any(OfTheDraws) && sides.Any(side => IsNumber(side, expectedRed, 1))))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }

            // What is written comes before any visual, one that writes the answer over the draws beside an equal fraction too (PR 188 review).
            DisclosureDecision[] ways = [ForShare(facts, red, balls, expectedDraws), ForShare(facts, lowestRed, lowestBalls, expectedDraws), ForTimes(facts, red, expectedDraws / balls)];
            if (ways.FirstOrDefault(way => way.Where == DisclosureSource.Expression) is { } written)
            {
                return written;
            }

            if (facts.Visuals.Any(v => WrittenInLowestTerms(v).Contains((expectedRed, expectedDraws))
                || (v.Type == QuestionForms.EqualFraction && Attribute(v, "c") == expectedDraws && Attribute(v, "a") * (long)expectedDraws == (long)expectedRed * Attribute(v, "b"))))
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            return ways.FirstOrDefault(way => way.Discloses) ?? DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.SimilarTriangles && instance.C is int similarC && SimilarTriangles.Supports(instance.A, instance.B, similarC))
        {
            return ForSimilar(facts, instance.A, instance.B, similarC);
        }

        if (instance.Form == QuestionForms.DivisionRemainder && DivisionRemainder.Supports(instance.A, instance.B))
        {
            return ForRemainder(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.FractionMixed && FractionMixed.Supports(instance.A, instance.B))
        {
            return ForFractionMixed(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.DecimalFraction)
        {
            return ForDecimalFraction(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.FractionDecimal)
        {
            return ForFractionDecimal(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.FractionProduct && instance.C is int upper && instance.D is int lower)
        {
            return ForFractionProduct(facts, instance.A, instance.B, upper, lower);
        }

        // With a percent explorer the learner can make every grid, and read its percentage (specs/017 FR-008).
        if (instance.Form == QuestionForms.HundredGrid)
        {
            return facts.Visuals.Any(v => v.Type == "percent-explorer") ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
        }

        if (instance.Form == QuestionForms.FractionOf && instance.C is int whole)
        {
            return ForShare(facts, instance.A, instance.B, whole);
        }

        if (instance.Form == QuestionForms.PercentOf)
        {
            return ForShare(facts, instance.A, PercentParts.Whole, instance.B, instance.A);
        }

        if (instance.Form == QuestionForms.FractionPercent)
        {
            return ForPercentage(facts, instance.A, instance.B);
        }

        if (instance.Form is QuestionForms.GridPerimeter or QuestionForms.SidePerimeter)
        {
            return ForPerimeter(facts, instance.A, instance.B);
        }

        if (instance.Form is QuestionForms.GridArea or QuestionForms.SideArea)
        {
            return ForArea(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.LPerimeter && instance.C is int cutWidth && instance.D is int cutHeight)
        {
            // An L-shape's perimeter is that of the rectangle around it (specs/018 edge cases).
            var around = ForPerimeter(facts, instance.A, instance.B);
            return around.Discloses || !LShaped(facts, "l-perimeter", instance.A, instance.B, cutWidth, cutHeight)
                ? around
                : new DisclosureDecision(true, DisclosureSource.Visual);
        }

        if (instance.Form == QuestionForms.LArea && instance.C is int width && instance.D is int height)
        {
            return ForLArea(facts, instance.A, instance.B, width, height);
        }

        if (instance.Form is QuestionForms.SquareNumber or QuestionForms.Power)
        {
            return ForPower(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.SquareRoot && PowerFigure.Root(instance.A) is int root)
        {
            return ForRoot(facts, root);
        }

        if (instance.Form == QuestionForms.Hypotenuse && RightTriangle.Hypotenuse(instance.A, instance.B) is int hypotenuse)
        {
            return ForTriangle(facts, instance.A, instance.B, hypotenuse, hypotenuse);
        }

        if (instance.Form == QuestionForms.Leg && RightTriangle.Leg(instance.A, instance.B) is int leg)
        {
            return ForTriangle(facts, instance.A, leg, instance.B, leg);
        }

        if (instance.Form is QuestionForms.GroupsOf or QuestionForms.Times || (instance.Form == QuestionForms.TwoDigitProduct && TwoDigitProduct.Supports(instance.A, instance.B)) || (instance.Form == QuestionForms.LongProduct && LongProduct.Supports(instance.A, instance.B)))
        {
            return ForTimes(facts, instance.A, instance.B);
        }

        if ((instance.Form == QuestionForms.Quotient && instance.B > 0) || (instance.Form == QuestionForms.TwoDigitQuotient && TwoDigitQuotient.Supports(instance.A, instance.B)))
        {
            return ForQuotient(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.SignedProduct)
        {
            return ForSignedProduct(facts, instance.A, instance.B);
        }

        if (instance.Form == QuestionForms.SignedQuotient && SignedArithmetic.QuotientSupports(instance.A, instance.B))
        {
            // Or a line whose zero is that quotient: -12 : 3 for y = 3x + 12 (specs/104).
            return facts.Visuals.Any(v => v.Type == QuestionForms.LineZero && LineZero.Supports(Attribute(v, "a"), Attribute(v, "b")) && (-Attribute(v, "b"), Attribute(v, "a")) == (instance.A, instance.B))
                ? new DisclosureDecision(true, DisclosureSource.Visual)
                : ForSignedQuotient(facts, instance.A, instance.B);
        }

        return ForSum(facts, instance.A, instance.B);
    }

    /// <summary>
    /// <c>p · q</c> as a lesson may write it, with the negative numbers as <see cref="LessonFacts.Normalize"/> leaves them: a
    /// negative first factor with or without brackets, a negative second one in brackets (specs/021 FR-005).
    /// </summary>
    private static IEnumerable<string> SignedCalculations(int p, char operation, int q)
    {
        var second = q < 0 ? Text($"({q})") : Text($"{q}");
        yield return Text($"{p}{operation}{second}");
        if (p < 0)
        {
            yield return Text($"({p}){operation}{second}");
        }
    }

    /// <summary>
    /// <c>a · b</c> with a negative factor (specs/021 FR-005): the product in either order with its result, on either side;
    /// a list of products that writes it on any of its rows, which a list for another product may do; or a division whose
    /// last step writes it turned round.
    /// </summary>
    private static DisclosureDecision ForSignedProduct(LessonFacts facts, int a, int b)
    {
        var calculations = SignedCalculations(a, '·', b).Concat(SignedCalculations(b, '·', a)).ToArray();
        if (Written(facts, calculations, (long)a * b))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        bool Asked(int p, int q) => (p, q) == (a, b) || (p, q) == (b, a);
        var shown = facts.Visuals.Any(v => (v.Type, Attribute(v, "a"), Attribute(v, "b")) switch
        {
            ("signed-product", int va, int vb) => SignedArithmetic.ProductSupports(va, vb) && SignedArithmetic.Pattern(va, vb).Any(row => Asked(row[0], row[1])),
            ("signed-quotient", int va, int vb) => SignedArithmetic.QuotientSupports(va, vb) && Asked(va / vb, vb),
            (QuestionForms.ExpandBrackets or QuestionForms.FactorOut, _, _) => BracketProduct(v) is var (one, other) && Asked(one, other), // specs/088
            _ => false,
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a : b</c> with a negative number (specs/021 FR-005): the division with its result, or the answer times the
    /// divisor, either way round, with <c>a</c>; a visual that steps through the same division, or through the division of
    /// <c>a</c> by the answer, whose last step writes the same product; or a list of products that writes the answer times
    /// the divisor.
    /// </summary>
    private static DisclosureDecision ForSignedQuotient(LessonFacts facts, int a, int b)
    {
        var x = a / b;
        if (Written(facts, SignedCalculations(a, '÷', b).ToArray(), x)
            || Written(facts, SignedCalculations(x, '·', b).Concat(SignedCalculations(b, '·', x)).ToArray(), a))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        bool Product(int p, int q) => (p, q) == (x, b) || (p, q) == (b, x);
        var shown = facts.Visuals.Any(v => (v.Type, Attribute(v, "a"), Attribute(v, "b")) switch
        {
            ("signed-quotient", int va, int vb) => SignedArithmetic.QuotientSupports(va, vb) && va == a && (vb == b || va / vb == b),
            ("signed-product", int va, int vb) => SignedArithmetic.ProductSupports(va, vb) && SignedArithmetic.Pattern(va, vb).Any(row => Product(row[0], row[1])),
            (QuestionForms.ExpandBrackets or QuestionForms.FactorOut, _, _) => BracketProduct(v) is var (one, other) && Product(one, other), // PR 171 review
            _ => false,
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a · b</c>, or <c>a</c> equal groups of <c>b</c> (specs/020 FR-008): <c>a · b</c> or <c>b · a</c>, with any
    /// multiplication sign, or <c>b</c> added <c>a</c> times or <c>a</c> added <c>b</c> times, with the result; a visual
    /// that steps through the same product, turned or not, as groups or as rows, or through a division of the product by
    /// <c>a</c> or <c>b</c>; or a times explorer, which can make any product up to 10 · 10.
    /// </summary>
    private static DisclosureDecision ForTimes(LessonFacts facts, int a, int b)
    {
        static IEnumerable<string> Added(int term, int times) => times >= 2 ? [string.Join("+", Enumerable.Repeat(Text($"{term}"), times))] : [];

        var x = (long)a * b;
        string[] written = [Text($"{a}·{b}"), Text($"{b}·{a}"), .. Added(b, a), .. Added(a, b)];
        if (Written(facts, written, x) || InParts(facts, a, b))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        bool Same(LessonVisual v) => (Attribute(v, "a"), Attribute(v, "b")) is var (va, vb) && ((va, vb) == (a, b) || (va, vb) == (b, a));
        var shown = facts.Visuals.Any(v => v.Type switch
        {
            "groups-of" or "times" => Same(v),
            QuestionForms.ExpandBrackets or QuestionForms.FactorOut => BracketProduct(v) is var (one, other) && ((one, other) == (a, b) || (one, other) == (b, a)),
            QuestionForms.FractionTimes => CountsParts(v) && Same(v),
            QuestionForms.CircleCircumference or QuestionForms.CircleArea or QuestionForms.CircleDiameter or QuestionForms.CylinderVolume => CircleFacts(v).Any(f => f.Product == x && ((f.One, f.Other) == (a, b) || (f.One, f.Other) == (b, a))),
            QuestionForms.WholeByFraction => FitFacts(v).Any(f => f.Product == x && ((f.One, f.Other) == (a, b) || (f.One, f.Other) == (b, a))),
            QuestionForms.MapScale => ScaleFacts(v).Any(f => f.Product == x && ((f.One, f.Other) == (a, b) || (f.One, f.Other) == (b, a))),
            QuestionForms.SimpleInterest => InterestFacts(v).Any(f => f.Product == x && ((f.One, f.Other) == (a, b) || (f.One, f.Other) == (b, a))),
            QuestionForms.Combinations or QuestionForms.CuboidVolume => ChoiceFacts(v).Any(f => f.Product == x && ((f.One, f.Other) == (a, b) || (f.One, f.Other) == (b, a))),
            QuestionForms.FractionShare => ShareFact(v) is var (all, one, other) && all == x && ((one, other) == (a, b) || (one, other) == (b, a)),
            "quotient" => Attribute(v, "a") == x && (Attribute(v, "b") == a || Attribute(v, "b") == b),
            QuestionForms.EquationPair => PairSolved(v) is var (count, _, each) && ((count, each) == (a, b) || (each, count) == (a, b)), // specs/092
            "times-explorer" => Multiplication.TimesSupports(a, b),
            _ => ProductFacts(v).Any(f => f == (a, b) || f == (b, a)) || Divisions(v).Any(d => d.Whole == x && (d.By == a || d.By == b)), // specs/096
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a : b</c> (specs/020 FR-008): <c>a : b</c> or <c>a ÷ b</c> with the result, or the answer times <c>b</c>, either
    /// way round, with <c>a</c>; a visual that steps through the same division, or the product of <c>b</c> and the
    /// answer, turned or not; or a times explorer.
    /// </summary>
    private static DisclosureDecision ForQuotient(LessonFacts facts, int a, int b)
    {
        if (a % b != 0)
        {
            return DisclosureDecision.No;
        }

        var x = a / b;
        if (Written(facts, [Text($"{a}÷{b}"), Text($"{a}/{b}")], x) || Written(facts, [Text($"{x}·{b}"), Text($"{b}·{x}")], a))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type switch
        {
            "quotient" => Attribute(v, "a") == a && Attribute(v, "b") == b,
            QuestionForms.ExpandBrackets or QuestionForms.FactorOut => BracketProduct(v) is var (one, other) && ((one, other) == (x, b) || (one, other) == (b, x)), // PR 171 review
            "groups-of" or "times" => (Attribute(v, "a"), Attribute(v, "b")) is var (va, vb) && ((va, vb) == (x, b) || (va, vb) == (b, x)),
            QuestionForms.CircleCircumference or QuestionForms.CircleArea or QuestionForms.CircleDiameter or QuestionForms.CylinderVolume => CircleFacts(v).Any(f => f.Product == a && (f.One == b || f.Other == b)),
            QuestionForms.WholeByFraction => FitFacts(v).Any(f => f.Product == a && (f.One == b || f.Other == b)),
            QuestionForms.MapScale => ScaleFacts(v).Any(f => f.Product == a && (f.One == b || f.Other == b)),
            QuestionForms.SimpleInterest => InterestFacts(v).Any(f => f.Product == a && (f.One == b || f.Other == b)),
            QuestionForms.Combinations or QuestionForms.CuboidVolume => ChoiceFacts(v).Any(f => f.Product == a && (f.One == b || f.Other == b)),
            QuestionForms.FractionShare => ShareFact(v) is var (all, one, other) && all == a && (one == b || other == b),
            QuestionForms.FractionTimes => CountsParts(v) && (Attribute(v, "a"), Attribute(v, "b")) is var (va, vb) && ((va, vb) == (x, b) || (va, vb) == (b, x)),
            QuestionForms.EquationPair => PairSolved(v) is var (count, total, _) && total == a && (count == b || count == x), // specs/092
            "times-explorer" => Multiplication.TimesSupports(x, b),
            _ => ProductFacts(v).Any(f => f == (x, b) || f == (b, x)) || Divisions(v).Contains((a, b)), // specs/096
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a/b</c> of <c>c</c>, or <c>a %</c> of <c>c</c> with <c>b</c> = 100 (specs/017 FR-008): the calculations that
    /// find it with the whole cut into any number of equal parts, with their results; or a visual that names this share of
    /// the same number on any of its steps.
    /// </summary>
    private static DisclosureDecision ForShare(LessonFacts facts, int a, int b, int c, int? percent = null)
    {
        var part = percent is int p ? Text($"{p}%") : Text($"{a}/{b}");
        if (Partitioned(facts, a, b, c) || Written(facts, [$"{part}·{c}", $"{c}·{part}"], (long)a * c / b))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return Shares(facts).Any(s => s.Whole == c && s.Parts * a == s.Taken * b) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>A share a visual names on one of its steps: <c>Taken/Parts</c> of <c>Whole</c>, or as a percentage when there is no whole.</summary>
    private readonly record struct Share(long Taken, long Parts, int? Whole);

    /// <summary>
    /// Every share the lesson's visuals name: the parts a stepped bar takes and the one part it names before them, in the
    /// number and, on a percent bar, in percent; and each stop of a percent-bar explorer.
    /// </summary>
    private static IEnumerable<Share> Shares(LessonFacts facts)
    {
        foreach (var v in facts.Visuals)
        {
            int Value(string name) => v.Attributes.TryGetValue(name, out var value) ? value : 0;
            switch (v.Type)
            {
                case "fraction-of" when Value("b") > 0:
                    yield return new Share(Value("a"), Value("b"), Value("c"));
                    yield return new Share(1, Value("b"), Value("c"));
                    break;
                case QuestionForms.ExpectedCount when ExpectedCount.Supports(Value("a"), Value("b"), Value("c")):
                    yield return new Share(Value("a"), Value("a") + Value("b"), Value("c")); // specs/101
                    yield return new Share(1, Value("a") + Value("b"), Value("c"));
                    break;
                case QuestionForms.PyramidVolume when Pyramid.Supports(Value("a"), Value("b"), Value("c")):
                    yield return new Share(1, 3, Pyramid.Box(Value("a"), Value("b"), Value("c"))); // a third of the box (specs/107)
                    break;
                case QuestionForms.RatioShare when RatioShare.Supports(Value("a"), Value("b"), Value("c")):
                    yield return new Share(Value("a"), Value("a") + Value("b"), Value("c")); // specs/038, counted from specs/101
                    yield return new Share(1, Value("a") + Value("b"), Value("c"));
                    break;
                case QuestionForms.WholeByFraction when WholeByFraction.Supports(Value("a"), Value("b"), Value("c")) && WholeByFraction.Fits(Value("a"), Value("b"), Value("c")):
                    // 4 : 2/3 = 6, so 2/3 of 6 is 4 (specs/075).
                    yield return new Share(Value("b"), Value("c"), WholeByFraction.Answer(Value("a"), Value("b"), Value("c")).Numerator);
                    break;
                case "percent-of" when Value("a") > 0:
                    var (coloured, parts) = PercentParts.Of(Value("a"));
                    foreach (var taken in new[] { coloured, 1 })
                    {
                        yield return new Share(taken, parts, Value("b"));
                        yield return new Share(taken, parts, null);
                    }

                    break;
                case QuestionForms.SimpleInterest when InterestOf(v) is var (amount, rate, months):
                    // So many percent of the amount, and the months as equal parts of a year's interest (specs/083).
                    yield return new Share(rate, PercentParts.Whole, amount);
                    if (!SimpleInterest.IsYears(months))
                    {
                        yield return new Share(SimpleInterest.Part(months).Taken, SimpleInterest.Part(months).Parts, SimpleInterest.Year(amount, rate));
                        yield return new Share(1, SimpleInterest.Part(months).Parts, SimpleInterest.Year(amount, rate));
                    }

                    break;
                case "fraction-percent" when Value("b") > 0:
                    yield return new Share(Value("a"), Value("b"), null);
                    yield return new Share(1, Value("b"), null);
                    break;
                case "percent-bar-explorer" when PercentBarExplorer.Supports(Value("whole")):
                    var stops = PercentParts.Whole / PercentBarExplorer.Step;
                    for (var stop = 1; stop <= stops; stop++)
                    {
                        yield return new Share(stop, stops, Value("whole"));
                        yield return new Share(stop, stops, null);
                    }

                    break;
            }
        }
    }

    /// <summary>
    /// Whether the lesson finds <c>a/b</c> of <c>c</c> through any number of equal parts that takes whole parts: 60 % of 30
    /// as three fifths, 30 : 5 = 6 and 3 · 6 = 18, or as six tenths, 30 : 10 = 3 and 6 · 3 = 18.
    /// </summary>
    private static bool Partitioned(LessonFacts facts, int a, int b, int c) =>
        Enumerable.Range(2, Math.Max(c - 1, 0)).Any(parts => c % parts == 0 && (long)a * parts % b == 0 && Calculated(facts, (int)((long)a * parts / b), parts, c));

    /// <summary>
    /// <c>a/b = ? %</c> (specs/017 FR-008): one equality that writes the fraction and its percentage, or the fraction with
    /// 100 below the line; the calculations of <see cref="Calculated"/> with a whole of 100; or a visual for it.
    /// </summary>
    private static DisclosureDecision ForPercentage(LessonFacts facts, int a, int b)
    {
        var (given, percentage) = (Text($"{a}/{b}"), (long)a * PercentParts.Whole / b);
        string[] sought = [Text($"{percentage}%"), Text($"{percentage}\\%"), Text($"{percentage}/100")];
        if (facts.Expressions.Any(e => e.Normalized.Split('=') is var parts && parts.Contains(given, StringComparer.Ordinal) && parts.Intersect(sought, StringComparer.Ordinal).Any())
            || Partitioned(facts, a, b, PercentParts.Whole))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return Shares(facts).Any(s => s.Whole is null && s.Parts * a == s.Taken * b) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// The perimeter of a rectangle <c>a</c> by <c>b</c> (specs/018 FR-008): the four sides added in an order the steps
    /// use, or twice their sum, with the result; a visual that steps through the same rectangle, either way round, or an
    /// L-shape with it around; or a perimeter explorer, which can make it.
    /// </summary>
    private static DisclosureDecision ForPerimeter(LessonFacts facts, int a, int b)
    {
        var x = RectangleFigure.Perimeter(a, b);
        var written = new[] { (a, b), (b, a) }.SelectMany(s => new[]
        {
            Text($"{s.Item1}+{s.Item2}+{s.Item1}+{s.Item2}"),
            Text($"{s.Item1}+{s.Item1}+{s.Item2}+{s.Item2}"),
            Text($"2·({s.Item1}+{s.Item2})"),
            Text($"({s.Item1}+{s.Item2})·2"),
            Text($"2·{s.Item1}+2·{s.Item2}"),
        }).Distinct(StringComparer.Ordinal).ToArray();
        if (Written(facts, written, x))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type switch
        {
            "grid-perimeter" or "side-perimeter" => Sized(v, a, b),
            "l-perimeter" => LShapeOf(v) is not null && Sized(v, a, b),
            "perimeter-explorer" => RectangleExplorer.Supports(a, b),
            _ => false,
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// The area of a rectangle <c>a</c> by <c>b</c> (specs/018 FR-008): <c>a · b</c> in either order with the result; a
    /// visual that steps through the same rectangle, either way round, or an L-shape that is cut into it; or an area
    /// explorer, which can make it.
    /// </summary>
    private static DisclosureDecision ForArea(LessonFacts facts, int a, int b)
    {
        if (Written(facts, [Text($"{a}·{b}"), Text($"{b}·{a}")], RectangleFigure.Area(a, b)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type switch
        {
            "grid-area" or "side-area" => Sized(v, a, b),
            QuestionForms.LongProduct or QuestionForms.TwoDigitProduct => ProductFacts(v).Any(f => f == (a, b) || f == (b, a)), // drawn as rectangles (PR 183 review)
            "l-area" => LShapeOf(v) is var (va, vb, vc, vd) && LShapeFigure.Cut(va, vb, vc, vd) is var (bottom, top)
                && new[] { bottom, top }.Any(r => (r.Width, r.Height) == (a, b) || (r.Width, r.Height) == (b, a)),
            "area-explorer" => RectangleExplorer.Supports(a, b),
            QuestionForms.AreaUnit => a == b && SquaresAcross(v, a),
            QuestionForms.PyramidVolume => Pyramid.Supports(Attribute(v, "a"), Attribute(v, "b"), Attribute(v, "c")) && Sized(v, a, b), // the base (specs/107)
            _ => false,
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// The area of an L-shape (specs/018 FR-008): <c>ab − cd</c>, or the two rectangles of either cut added, each with its
    /// factors in either order, with the result; or a visual that steps through the same L-shape.
    /// </summary>
    private static DisclosureDecision ForLArea(LessonFacts facts, int a, int b, int c, int d)
    {
        static IEnumerable<string> Products((int Width, int Height) r) => [Text($"{r.Width}·{r.Height}"), Text($"{r.Height}·{r.Width}")];

        var (bottom, top) = LShapeFigure.Cut(a, b, c, d);
        var (left, right) = LShapeFigure.UprightCut(a, b, c, d);
        var removed = from whole in Products((a, b)) from cut in Products((c, d)) select $"{whole}-{cut}";
        var added = from pair in new[] { (bottom, top), (top, bottom), (left, right), (right, left) }
                    from first in Products(pair.Item1)
                    from second in Products(pair.Item2)
                    select $"{first}+{second}";
        if (Written(facts, removed.Concat(added).Distinct(StringComparer.Ordinal).ToArray(), LShapeFigure.Area(a, b, c, d)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return LShaped(facts, "l-area", a, b, c, d) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a^b</c> (specs/019 FR-008): <c>a^b</c>, or its <c>b</c> factors, with the result; a visual that steps through the
    /// same power; or, for a square number, a square-root visual of the same square or a square explorer, which can make it.
    /// </summary>
    private static DisclosureDecision ForPower(LessonFacts facts, int a, int b)
    {
        var x = PowerFigure.Value(a, b);
        var factors = string.Join("·", Enumerable.Repeat(Text($"{a}"), b));
        string[] written = b == 2 ? [Text($"{a}^{b}"), Text($"{a}²"), factors] : b == 3 ? [Text($"{a}^{b}"), Text($"{a}³"), factors] : [Text($"{a}^{b}"), factors];
        if (Written(facts, written, x))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type switch
        {
            "square-number" or "power" => Attribute(v, "a") == a && Attribute(v, "b") == b,
            QuestionForms.AreaUnit => b == 2 && SquaresAcross(v, a),
            "square-root" => b == 2 && Attribute(v, "a") == a * a,
            "square-explorer" => b == 2 && SquareExplorer.Supports(a),
            _ => false,
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// The square root of <c>root²</c> (specs/019 FR-008): <c>√(root²)</c> with the root, or the root times itself, or
    /// squared, with the square; a visual that steps through the same square root, or the square of the same root as a
    /// square number or a power; or a square explorer.
    /// </summary>
    private static DisclosureDecision ForRoot(LessonFacts facts, int root)
    {
        var square = root * root;
        if (Written(facts, [Text($"\\sqrt{{{square}}}")], root) || Written(facts, [Text($"{root}·{root}"), Text($"{root}^2"), Text($"{root}²")], square))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type switch
        {
            QuestionForms.AreaUnit => SquaresAcross(v, root),
            "square-root" => Attribute(v, "a") == square,
            "square-number" or "power" => Attribute(v, "a") == root && Attribute(v, "b") == 2,
            "square-explorer" => SquareExplorer.Supports(root),
            _ => false,
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// A right triangle with short sides <c>a</c> and <c>b</c> and hypotenuse <c>c</c>, whose side <c>x</c> is asked
    /// (specs/019 FR-008): <c>√(x²)</c> with <c>x</c>, the last step of either form; the whole triangle worked out, the
    /// square of each short side and <c>√(c²)</c> with <c>c</c>, which also gives a leg from the other; or a visual that
    /// steps through the same triangle, mirrored or not, with either form.
    /// </summary>
    private static DisclosureDecision ForTriangle(LessonFacts facts, int a, int b, int c, int x)
    {
        bool Root(int side) => Written(facts, [Text($"\\sqrt{{{(long)side * side}}}")], side);
        bool Square(int side) => Written(facts, [Text($"{side}^2"), Text($"{side}²"), Text($"{side}·{side}")], (long)side * side);
        if (Root(x) || (Root(c) && Square(a) && Square(b)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        bool Legs(int p, int q) => (p, q) == (a, b) || (p, q) == (b, a);
        var shown = facts.Visuals.Any(v => v.Type switch
        {
            "hypotenuse" => Legs(Attribute(v, "a"), Attribute(v, "b")),
            "leg" => Attribute(v, "b") == c && RightTriangle.Leg(Attribute(v, "a"), c) is int other && Legs(Attribute(v, "a"), other),
            _ => false,
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    private static int Attribute(LessonVisual v, string name) => v.Attributes.TryGetValue(name, out var value) ? value : int.MinValue;

    /// <summary>Whether a visual of this type steps through the rectangle <c>a</c> by <c>b</c>, either way round.</summary>
    private static bool Sized(LessonVisual v, int a, int b) =>
        v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && ((va, vb) == (a, b) || (va, vb) == (b, a));

    private static (int A, int B, int C, int D)? LShapeOf(LessonVisual v) =>
        v.Attributes.TryGetValue("a", out var a) && v.Attributes.TryGetValue("b", out var b) && v.Attributes.TryGetValue("c", out var c) && v.Attributes.TryGetValue("d", out var d)
        && LShapeFigure.Supports(a, b, c, d) ? (a, b, c, d) : null;

    /// <summary>Whether a visual of this type steps through the same L-shape.</summary>
    private static bool LShaped(LessonFacts facts, string type, int a, int b, int c, int d) =>
        facts.Visuals.Any(v => v.Type == type && LShapeOf(v) == (a, b, c, d));

    /// <summary>Whether the lesson writes <c>c ÷ b</c> with its result and, when <c>a</c> is more than 1, <c>a</c> times that with its result.</summary>
    private static bool Calculated(LessonFacts facts, int a, int b, int c)
    {
        if (b < 1 || c % b != 0)
        {
            return false;
        }

        long each = c / b;
        return Written(facts, [Text($"{c}÷{b}")], each) && (a == 1 || Written(facts, [Text($"{a}·{each}"), Text($"{each}·{a}")], a * each));
    }

    /// <summary>One of the calculations and then its result, perhaps with steps between. The result may have a percent sign, and so may the numbers of a calculation given without one.</summary>
    private static bool Written(LessonFacts facts, string[] calculations, long result) => facts.Expressions.Any(e =>
    {
        static string Bare(string part) => part.Replace("\\%", string.Empty, StringComparison.Ordinal).Replace("%", string.Empty, StringComparison.Ordinal);
        // The result may stand on either side of the calculation: 56 = 7·8 answers 7·8 as much as 7·8 = 56 does (PR 101
        // review). A calculation alone, with no result in the same equality, still reveals nothing.
        var parts = e.Normalized.Split('=');
        var at = Array.FindIndex(parts, p => new[] { p, Bare(p), Ungrouped(Bare(p)) }.Any(written => calculations.Contains(written, StringComparer.Ordinal)));
        return at >= 0 && parts.Where((_, i) => i != at).Any(p => Ungrouped(Bare(p)) == Text($"{result}"));
    });

    /// <summary>Without the brackets that change nothing: round a number, a product that is a term, or the whole, as in 17 - (3 · 5) (PR 180 review).</summary>
    private static string Ungrouped(string part) => GroupedWhole().Replace(GroupedTerm().Replace(GroupedNumber().Replace(part, "$1"), "$1"), "$1");

    [GeneratedRegex(@"(?<=^|[-+·÷/(])\(([0-9]+)\)(?=$|[-+·÷/)])", RegexOptions.CultureInvariant)]
    private static partial Regex GroupedNumber();

    [GeneratedRegex(@"(?<=^|[-+])\(([0-9]+(?:·[0-9]+)+)\)(?=$|[-+])", RegexOptions.CultureInvariant)]
    private static partial Regex GroupedTerm();

    [GeneratedRegex(@"^\(([^()]*)\)$", RegexOptions.CultureInvariant)]
    private static partial Regex GroupedWhole();

    /// <summary>
    /// A product worked out in parts (specs/100 FR-004): one or both numbers split into tens and ones, as <c>23 · 10 + 23 · 4 = 322</c>, the
    /// four parts in any order, or a sum in brackets, <c>(20 + 3) · 14 = 322</c>; or each part written with its value, and then their sum with its
    /// value, in one round or two.
    /// </summary>
    private static bool InParts(LessonFacts facts, int a, int b)
    {
        static int[] Split(int n) => n > 10 && n % 10 != 0 ? [n - (n % 10), n % 10] : [n];
        bool Known(int one, int other) => Written(facts, [Text($"{one}·{other}"), Text($"{other}·{one}")], (long)one * other) || Halves(one, other) || Halves(other, one);
        bool Halves(int n, int by) => Split(n) is [var tens, var ones] && Written(facts, [Text($"{tens * by}+{ones * by}"), Text($"{ones * by}+{tens * by}")], (long)n * by) && Known(tens, by) && Known(ones, by);

        if (Halves(a, b) || Halves(b, a))
        {
            return true;
        }
        // The parts added in any rounds, as 200 + 12 = 212, 30 + 80 = 110, and 212 + 110 = 322 (PR 183 review). A set of parts, one bit for
        // each, is found when it is a part written with its value, or a sum of found sets that share none, written with its value.
        bool InRounds((int One, int Other)[] parts)
        {
            int Worth(int set) => parts.Where((_, i) => (set >> i & 1) == 1).Sum(p => p.One * p.Other);
            var found = Enumerable.Range(0, parts.Length).Where(i => Known(parts[i].One, parts[i].Other)).Select(i => 1 << i).ToHashSet();
            var sums = facts.Expressions.Select(e => e.Normalized.Split('=').Select(Ungrouped).ToArray())
                .SelectMany(sides => sides.Select(side => Terms(side, "·")).OfType<int[][]>().Where(terms => terms.Length > 1 && terms.All(t => t.Length == 1))
                    .Select(terms => terms.Select(t => t[0]).ToArray()).Where(terms => sides.Contains(Text($"{terms.Sum()}"), StringComparer.Ordinal))).ToList();
            IEnumerable<int> Sets(int[] terms, int at, int taken) => at == terms.Length ? [taken]
                : found.Where(set => (set & taken) == 0 && Worth(set) == terms[at]).ToList().SelectMany(set => Sets(terms, at + 1, taken | set));
            for (var before = -1; before != found.Count;)
            {
                before = found.Count;
                foreach (var set in sums.Where(terms => terms.Length <= parts.Length).SelectMany(terms => Sets(terms, 0, 0)).ToList())
                {
                    found.Add(set);
                }
            }

            return found.Contains((1 << parts.Length) - 1);
        }

        static (int, int) Ordered(int one, int other) => (Math.Min(one, other), Math.Max(one, other));

        int[][] firsts = [[a], Split(a)];
        int[][] seconds = [[b], Split(b)];
        var x = Text($"{(long)a * b}");
        foreach (var parts in firsts.SelectMany(_ => seconds, (first, second) => first.SelectMany(_ => second, Ordered).Order().ToArray()).Where(parts => parts.Length > 1))
        {
            bool Products(string part) => Terms(part, "·") is { } terms && terms.All(t => t.Length == 2) && terms.Select(t => Ordered(t[0], t[1])).Order().SequenceEqual(parts);
            bool Equal(Func<string, bool> working) => facts.Expressions.Select(e => e.Normalized.Split('=')).Any(sides => sides.Contains(x, StringComparer.Ordinal) && sides.Any(working));
            if (Equal(Products) || InRounds(parts))
            {
                return true;
            }
        }

        // A bracket for one of the numbers, or for both: the split number is added up inside it.
        bool Bracketed(string part) => part.Contains('(', StringComparison.Ordinal) && SplitFactors().Match(part) is { Success: true } match
            && Terms(match.Groups["one"].Value.Trim('(', ')'), "·") is { } one && Terms(match.Groups["other"].Value.Trim('(', ')'), "·") is { } other
            && Ordered(one.Sum(t => t[0]), other.Sum(t => t[0])) == Ordered(a, b); // any number of terms in it
        return facts.Expressions.Select(e => e.Normalized.Split('=')).Any(sides => sides.Contains(x, StringComparer.Ordinal) && sides.Any(Bracketed));
    }

    /// <summary>Numbers taken away one by one, or added together in brackets: 360-100-80-110 or 360-(100+80+110).</summary>
    [GeneratedRegex(@"^([0-9]{1,5})(?:((?:-[0-9]{1,5})+)|-\(([0-9]{1,5}(?:\+[0-9]{1,5})+)\))$", RegexOptions.CultureInvariant)]
    private static partial Regex TakenAway();

    [GeneratedRegex(@"^[0-9]{1,5}(?:\+[0-9]{1,5})+$", RegexOptions.CultureInvariant)]
    private static partial Regex Added();

    /// <summary>The terms of a sum, each as its factors, without the brackets around a term; or null when it is anything else.</summary>
    private static int[][]? Terms(string part, string times)
    {
        var terms = PlainProduct().Replace(part, "$1").Split('+').Select(term => term.Split(times)).ToArray();
        return terms.All(term => term.Length <= 2 && term.All(f => f.Length is > 0 and <= 5 && f.All(char.IsAsciiDigit)))
            ? [.. terms.Select(term => term.Select(f => int.Parse(f, CultureInfo.InvariantCulture)).ToArray())]
            : null;
    }

    [GeneratedRegex(@"\(([0-9]+·[0-9]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex PlainProduct();

    [GeneratedRegex(@"^(?<one>[0-9]+|\([0-9]+(?:\+[0-9]+)+\))·?(?<other>[0-9]+|\([0-9]+(?:\+[0-9]+)+\))$", RegexOptions.CultureInvariant)]
    private static partial Regex SplitFactors();

    private static string Text(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The area of a triangle (specs/036 FR-005): a visual of a triangle with the same base and height, either way round,
    /// which ends on the same calculation; or the calculation written with its result, as <c>6 · 4 : 2 = 12</c>, or the
    /// rectangle around it halved, <c>24 : 2 = 12</c>.
    /// </summary>
    private static DisclosureDecision ForTriangle(LessonFacts facts, int g, int h)
    {
        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.TriangleArea
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && ((va == g && vb == h) || (va == h && vb == g)));
        if (shown)
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        var rectangle = TriangleArea.Rectangle(g, h);
        string[] calculations =
        [
            Text($"{g}·{h}÷2"), Text($"{h}·{g}÷2"), Text($"({g}·{h})÷2"), Text($"({h}·{g})÷2"), Text($"{rectangle}÷2"),
            Text($"{g}·{h}/2"), Text($"{h}·{g}/2"), Text($"{rectangle}/2"), Text($"\\frac{{{g}·{h}}}{{2}}"), Text($"\\frac{{{h}·{g}}}{{2}}"),
            // A grouped numerator over a slash, {6 · 4}/2, renders as the same stacked fraction (PR 117 review).
            Text($"{{{g}·{h}}}/2"), Text($"{{{h}·{g}}}/2"),
        ];
        return Written(facts, calculations, TriangleArea.Answer(g, h))
            ? new DisclosureDecision(true, DisclosureSource.Expression)
            : DisclosureDecision.No;
    }

    /// <summary>
    /// The area of a parallelogram (specs/049 FR-005): a visual of a parallelogram with the same base and height, either
    /// way round, which ends on the same calculation; or the calculation written with its result, as <c>6 · 4 = 24</c>.
    /// </summary>
    private static DisclosureDecision ForParallelogram(LessonFacts facts, int g, int h)
    {
        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.ParallelogramArea
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && ((va == g && vb == h) || (va == h && vb == g)));
        if (shown)
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        string[] calculations = [Text($"{g}·{h}"), Text($"{h}·{g}"), Text($"{g}\\times{h}"), Text($"{h}\\times{g}")];
        return Written(facts, calculations, ParallelogramArea.Answer(g, h))
            ? new DisclosureDecision(true, DisclosureSource.Expression)
            : DisclosureDecision.No;
    }

    /// <summary>
    /// The parts of an expression between its equals signs, bare of brackets, with a division as <c>÷</c>. π is read as 3.14 in
    /// brackets, so that it is multiplied by what stands next to it, and can also be divided by (specs/076, specs/077).
    /// </summary>
    private static string[] PiParts(LessonExpression e) => Sides(HalvedInBrackets().Replace(LessonFacts.Normalize(Improper(e.Source)), Halved));

    /// <summary>The sides of a normalized expression, with 3.14 for π, no brackets, and every fraction of more than numbers as a division.</summary>
    private static string[] Sides(string normalized) => StackedDivision().Replace(
        PlainFractions(normalized
                .Replace("\\approx", "=", StringComparison.Ordinal).Replace('≈', '=')
                .Replace("\\pi", "(3.14)", StringComparison.Ordinal).Replace("π", "(3.14)", StringComparison.Ordinal))
            .Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal),
        "$1÷$2").Split('=');

    /// <summary>A division of whole numbers in brackets, as the diameter halved in <c>3,14 · (8 : 2)^2</c> (PR 160 review).</summary>
    [GeneratedRegex(@"(?:\\left)?\(([0-9]{1,4})(?:÷|/|\\div)([0-9]{1,4})(?:\\right)?\)", RegexOptions.CultureInvariant)]
    private static partial Regex HalvedInBrackets();

    /// <summary>The quotient of such a division when it is whole, so that a square after the brackets is of that.</summary>
    private static string Halved(Match m)
    {
        var (whole, by) = (Number(m.Groups[1].Value), Number(m.Groups[2].Value));
        return by != 0 && whole % by == 0 ? Text($"({whole / by})") : m.Value;
    }

    /// <summary>
    /// The value of one factor, a whole number, a decimal, a square of one, as <c>4^2</c> or <c>4²</c>, or one of these divided by
    /// another, as <c>8/2</c>; or null.
    /// </summary>
    private static decimal? FactorValue(string factor)
    {
        if (factor.Split('÷', '/') is [var over, var under])
        {
            return FactorValue(over) is decimal top && FactorValue(under) is decimal bottom && bottom != 0 ? top / bottom : null;
        }

        var squared = factor.EndsWith("^2", StringComparison.Ordinal) ? 2 : factor.EndsWith('²') ? 1 : 0;
        return decimal.TryParse(factor[..^squared].Replace("{,}", ".", StringComparison.Ordinal).Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) && n < 10_000_000
            ? squared == 0 ? n : n * n
            : null;
    }

    /// <summary>
    /// The area of a circle (specs/077 FR-004), by its radius <c>r</c>: the lesson writes 3.14 or π times the radius times the
    /// radius, or times numbers that multiply to it, as <c>3,14 · 16</c> or <c>12,56 · 4</c>, equal to the area, or the area
    /// divided by one of two such numbers equal to the other; or has a visual of a circle whose working gives that area.
    /// </summary>
    private static DisclosureDecision ForCircleArea(LessonFacts facts, int r) => ForPiTimes(facts, r * r, [r]);

    /// <summary>
    /// A length of <c>paper</c> cm in the scale 1 : <c>scale</c> (specs/082 FR-004): the lesson writes the length on paper times what
    /// 1 cm is in reality equal to the real length, or the real length divided by one of them equal to the other, in the unit of
    /// the question, in metres, or in centimetres; or a visual steps through the same length in the same scale, either way.
    /// </summary>
    private static DisclosureDecision ForScale(LessonFacts facts, int paper, int scale)
    {
        var each = MapScale.PerCentimetre(scale);
        if (new[] { scale / 100_000m, scale / 100m, scale }.Any(one => WritesProduct(facts, paper, one)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        // 1 : 200 in metres and 1 : 200 000 in kilometres are the same calculation, and so is a visual of 6 · 2 (PR 165 review).
        if (each % DecimalSum.One == 0 && each / DecimalSum.One is var whole
            && (ForTimes(facts, paper, whole) is { Discloses: true } times ? times : ForQuotient(facts, paper * whole, whole)) is { Discloses: true } worked)
        {
            return worked;
        }

        return facts.Visuals.Any(v => (ScaleOf(v) is var (length, other) && (length, MapScale.PerCentimetre(other)) == (paper, each)) || ScaleDivisions(paper, scale).Any(d => ShowsDivision(v, d.Real, d.By, d.Other))) ? new DisclosureDecision(true, DisclosureSource.Visual)
            : DisclosureDecision.No;
    }

    /// <summary>The length on paper and the scale a visual steps through (specs/082), or null when it is of something else.</summary>
    private static (int Paper, int Scale)? ScaleOf(LessonVisual v) =>
        v.Type == QuestionForms.MapScale && v.Attributes.TryGetValue("a", out var a) && v.Attributes.TryGetValue("b", out var b) && v.Attributes.TryGetValue("c", out var c) && MapScale.Supports(a, b, c)
            ? (MapScale.PaperLength(a, b, c), b)
            : null;

    /// <summary>The real length divided by what 1 cm is and by the length on paper, in hundredths, as decimal calculations have them (specs/082).</summary>
    private static (int Real, int By, int Other)[] ScaleDivisions(int paper, int scale)
    {
        var (each, one) = (MapScale.PerCentimetre(scale), DecimalSum.One);
        return [(paper * each, each, paper * one), (paper * each, paper * one, each)];
    }

    /// <summary>
    /// The multiplication a scale's working writes, or its division read backwards (specs/082): the length on paper and what 1 cm
    /// is in reality, when that is whole.
    /// </summary>
    private static (int Product, int One, int Other)[] ScaleFacts(LessonVisual v) =>
        ScaleOf(v) is var (paper, scale) && MapScale.PerCentimetre(scale) % DecimalSum.One == 0 && MapScale.PerCentimetre(scale) / DecimalSum.One is var each ? [(paper * each, paper, each)] : [];

    /// <summary>
    /// A number outside brackets (specs/089 FR-004): in one equality the lesson writes the expression, of any letter, and the same
    /// with the answer in front of brackets, 6(2x + 3), or as a factor of each term, 6 · 2x + 6 · 3; or it shows the greatest common
    /// factor of the two numbers, as a lesson on common factors does.
    /// </summary>
    private static DisclosureDecision ForFactorOut(LessonFacts facts, int a, int b)
    {
        var x = FactorOut.Answer(a, b);
        bool Asked(string side, char letter) => HasNumber(side, b) && AllTerms(side) is { Count: 2 } terms && terms.Contains((letter, a)) && terms.Contains((NoLetter, b));
        char? Letter(string side) => LetterInBrackets(side, x, a / x, b / x)
            ?? (AllTerms(side) is { Count: 2 } terms && terms.Contains((NoLetter, b)) && terms.FindIndex(term => term.Letter != NoLetter && term.Number == a) is >= 0 and var at && IsFactorOfEach(side, x) ? terms[at].Letter : null);
        if (facts.Expressions.Any(e => e.Normalized.Split('=') is var sides && sides.Select(Letter).Any(letter => letter is char found && sides.Any(side => Asked(side, found)))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        // Expanding 6(2x + 3) ends in the same equation.
        if (facts.Visuals.Any(v => v.Type == QuestionForms.ExpandBrackets && ExpandBrackets.Supports(x, a / x, b / x) && (Attribute(v, "a"), Attribute(v, "b"), Attribute(v, "c")) == (x, a / x, b / x)))
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        var size = Math.Abs(b);
        return ForCommon(facts, QuestionForms.CommonFactor, Math.Min(a, size), Math.Max(a, size));
    }

    /// <summary>
    /// Whether each of two terms is written with the number as a factor, as 6 is in 6 · 2x − 6 · 3, 6 · 2x + 6 · (−3), and
    /// (6 · 2)x + 3 · 6 (PR 172 review).
    /// </summary>
    private static bool IsFactorOfEach(string side, int number)
    {
        // Brackets round a product say nothing about its factors, so they become signs of multiplication, from the inside out.
        for (var next = BracketedProduct().Replace(side, "·$1·"); next != side; next = BracketedProduct().Replace(side, "·$1·"))
        {
            side = next;
        }

        return side.TrimStart('-').Split('+', '-') is { Length: 2 } terms
            && terms.All(term => term.Split('·', StringSplitOptions.RemoveEmptyEntries) is { Length: > 1 } factors && factors.Any(factor => NumberBeforeLetter().Replace(factor, "$1") == Text($"{number}")));
    }

    /// <summary>A product, or one number or letter, alone in brackets, perhaps with a minus sign.</summary>
    [GeneratedRegex(@"\(-?([^()+\-]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex BracketedProduct();

    /// <summary>A number right before one letter, 6x.</summary>
    [GeneratedRegex(@"^([0-9]+)\p{L}$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberBeforeLetter();

    /// <summary>
    /// Expanding brackets (specs/088 FR-004): the lesson writes the same brackets, of any letter and with the number on either side,
    /// and in the same equality an expression worth as much that has the number without the letter worked out; or shows the product
    /// of the two numbers that give it, as any lesson on that product does.
    /// </summary>
    private static DisclosureDecision ForExpandBrackets(LessonFacts facts, int a, int b, int c)
    {
        var (first, x) = (ExpandBrackets.First(a, b), ExpandBrackets.Answer(a, c));
        if (facts.Expressions.Any(e => e.Normalized.Split('=') is var sides
            && sides.Select(side => LetterInBrackets(side, a, b, c)).FirstOrDefault(letter => letter is not null) is char letter
            && sides.Any(side => HasNumber(side, x) && AllTerms(side) is { } terms && terms.TrueForAll(term => term.Letter == letter || term.Letter == NoLetter)
                && terms.Where(term => term.Letter == letter).Sum(term => term.Number) == first && terms.Where(term => term.Letter == NoLetter).Sum(term => term.Number) == x)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return a > 0 && c > 0 ? ForTimes(facts, a, c) : ForSignedProduct(facts, a, c);
    }

    /// <summary>The letter in an expression that is <c>a(b · x + c)</c>, with its terms in either order and <c>a</c> on either side; null for any other.</summary>
    private static char? LetterInBrackets(string side, int a, int b, int c)
    {
        foreach (var (factor, inside) in NumberAndBrackets(side))
        {
            if (factor == a && AllTerms(inside) is { Count: 2 } terms && terms.Contains((NoLetter, c)) && terms.FindIndex(term => term.Letter != NoLetter && term.Number == b) is >= 0 and var at)
            {
                return terms[at].Letter;
            }
        }

        return null;
    }

    /// <summary>
    /// The number and what is in the brackets it is multiplied by, for 3(2x − 4), 3 · (2x + (−4)), (−3)(2x − 4), and (2x − 4) · 3
    /// (PR 171 review). A sign between the brackets and a number after them is no product.
    /// </summary>
    private static IEnumerable<(int Factor, string Inside)> NumberAndBrackets(string side)
    {
        if (side.EndsWith(')') && Partner(side, side.Length - 1, -1) is >= 0 and var open && NumberBefore().Match(side[..open]) is { Success: true } before)
        {
            yield return (int.Parse(before.Groups["number"].Value, CultureInfo.InvariantCulture), side[(open + 1)..^1]);
        }

        if (side.StartsWith('(') && Partner(side, 0, 1) is >= 0 and var close && NumberAfter().Match(side[(close + 1)..]) is { Success: true } after)
        {
            yield return (int.Parse(after.Groups["number"].Value, CultureInfo.InvariantCulture), side[1..close]);
        }
    }

    /// <summary>Where the bracket that belongs to the one at <paramref name="at"/> is, going one way; −1 if there is none.</summary>
    private static int Partner(string text, int at, int way)
    {
        var depth = 0;
        for (var i = at; i >= 0 && i < text.Length; i += way)
        {
            depth += text[i] == '(' ? way : text[i] == ')' ? -way : 0;
            if (depth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    [GeneratedRegex(@"^(?:(?<number>-?[0-9]{1,4})|\((?<number>-?[0-9]{1,4})\))·?$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberBefore();

    [GeneratedRegex(@"^·?(?:(?<number>[0-9]{1,4})|\((?<number>-?[0-9]{1,4})\))$", RegexOptions.CultureInvariant)]
    private static partial Regex NumberAfter();

    /// <summary>Whether a number is one of the terms as it is written, and not only what they come to: 12 in 6x + 12, but not in 6x + 3 · 4.</summary>
    private static bool HasNumber(string side, int number) =>
        Regex.IsMatch(BracketedNumber().Replace(side, "$1"), Text(number < 0 ? $@"(?:^|\()-{-number}(?:$|[+\-)])|[^·]-{-number}(?:$|[+\-)])" : (FormattableString)$@"(?:^|[(+]){number}(?:$|[+\-)])"), RegexOptions.CultureInvariant);

    /// <summary>A negative number in brackets that is added, 6x + (−12).</summary>
    [GeneratedRegex(@"\+\((-[0-9]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex BracketedNumber();

    /// <summary>
    /// The number in front of the brackets and the one without x in them, whose product the box of an expand-brackets or a
    /// factor-out visual shows on its last step; null for any other visual.
    /// </summary>
    private static (int One, int Other)? BracketProduct(LessonVisual visual) =>
        (visual.Type, Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c")) switch
        {
            (QuestionForms.ExpandBrackets, int a, int b, int c) when ExpandBrackets.Supports(a, b, c) => (a, c),
            (QuestionForms.FactorOut, int a, int b, _) when FactorOut.Supports(a, b) => (FactorOut.Answer(a, b), b / FactorOut.Answer(a, b)), // specs/089
            _ => null,
        };

    /// <summary>
    /// Two equations with two unknowns (specs/092 FR-004): <c>x</c> and its value follow both equations before one begins that x and y
    /// do not fit, or that cannot be read. An equation may be written in any order, multiplied or divided by a number, or with y alone, and in any two letters,
    /// either of them for x (PR 175 review). Or the lesson has a visual of the same equations, in either order when both add y.
    /// </summary>
    private static DisclosureDecision ForEquationPair(LessonFacts facts, int a, int b, int c, int d)
    {
        var (x, y) = (EquationPair.Answer(a, b, c, d), EquationPair.Other(a, b, c, d));
        var equations = facts.Expressions.SelectMany(e => PairSeparator().Split(e.Source)).SelectMany(line => PairComma().Split(line))
            .Select(line => Bracketed(line).Replace(';', '.').ToLowerInvariant().Split('=')).Where(members => members.Length > 1)
            .Select(members => (Members: members, Letters: string.Concat(members.SelectMany(member => Letter().Matches(member)).Select(letter => letter.Value).Distinct().Order()))).ToArray();

        bool Follows(char one, char other)
        {
            var (upper, lower) = (false, false);
            foreach (var (members, letters) in equations.Where(equation => equation.Letters.Length > 0))
            {
                if (upper && lower && ((members.Contains($"{one}") && members.Contains(Text($"{x}")))
                    || (members.Contains($"({one}.{other})") && members.Contains(Text($"({x}.{y})")))
                    || (members.Contains($"({other}.{one})") && members.Contains(Text($"({y}.{x})")))))
                {
                    return true;
                }

                // An equation that x and y fit goes on with the working; any other, or one that cannot be read, begins a new one.
                var sides = members.Select(member => Affine(member, one, other)).ToArray();
                var asks = letters.Length == 2;
                if (asks && AreEquation(sides, a, 1, c))
                {
                    upper = true;
                }
                else if (asks && AreEquation(sides, Math.Abs(b), Math.Sign(b), d))
                {
                    lower = true;
                }
                else if (!AreEqual(sides, x, y))
                {
                    (upper, lower) = (false, false);
                }
            }

            return false;
        }

        if (equations.Select(equation => equation.Letters).Where(letters => letters.Length == 2).Distinct().Any(letters => Follows(letters[0], letters[1]) || Follows(letters[1], letters[0])))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return facts.Visuals.Any(v => PairOf(v) is var (va, vb, vc, vd) && ((va, vb, vc, vd) == (a, b, c, d) || (vb > 0 && (vb, va, vd, vc) == (a, b, c, d))))
            ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>The numbers of a visual of two equations, if it can be shown (specs/092).</summary>
    private static (int A, int B, int C, int D)? PairOf(LessonVisual v) =>
        v.Type == QuestionForms.EquationPair && (Attribute(v, "a"), Attribute(v, "b"), Attribute(v, "c"), Attribute(v, "d")) is var (a, b, c, d) && EquationPair.Supports(a, b, c, d) ? (a, b, c, d) : null;

    /// <summary>The equation without y that such a visual solves, as 5x = 15 and x = 3.</summary>
    private static (int Count, int Total, int X)? PairSolved(LessonVisual v) =>
        PairOf(v) is var (a, b, c, d) && EquationPair.Together(a, b, c, d) is var (count, total) ? (count, total, total / count) : null;

    /// <summary>What two equal numbers may differ by when a third has been rounded, as 1/3 is.</summary>
    private const decimal Tiny = 0.000_000_000_001m;

    /// <summary>Whether every side can be read, and they all come to the same at x and y, next to how large their terms are.</summary>
    private static bool AreEqual((decimal X, decimal Y, decimal Alone)?[] sides, int x, int y)
    {
        var read = sides.OfType<(decimal X, decimal Y, decimal Alone)>().Select(side => (Terms: new[] { side.X * x, side.Y * y, side.Alone }, Value: (side.X * x) + (side.Y * y) + side.Alone)).ToArray();
        return read.Length == sides.Length && read.Max(side => side.Value) - read.Min(side => side.Value) <= Tiny * read.Max(side => side.Terms.Max(Math.Abs));
    }

    /// <summary>Whether two sides are the equation <c>number · x + sign · y = total</c>, times any number but 0.</summary>
    private static bool AreEquation((decimal X, decimal Y, decimal Alone)?[] sides, int number, int sign, int total)
    {
        if (sides is not [var (leftX, leftY, left), var (rightX, rightY, right)] || (leftY - rightY) * sign is var times && times == 0)
        {
            return false;
        }

        return Math.Abs(leftX - rightX - (number * times)) <= Tiny * Math.Abs(times) && Math.Abs(right - left - (total * times)) <= Tiny * Math.Abs(times);
    }

    /// <summary>
    /// How many x, how many y, and what alone a side with brackets, multiplications, and divisions comes to, as 2(x − 1) + y/3 is
    /// 2, 1/3, and −2; <c>one</c> is the letter for x. Null for anything else: another letter, letters multiplied together, a
    /// division by a letter or by zero, a number too large to matter, and a side too long to be one (PR 175 review).
    /// </summary>
    private static (decimal X, decimal Y, decimal Alone)? Affine(string side, char one, char other)
    {
        const decimal Large = 1_000_000_000;
        const int Long = 200;
        if (side.Length > Long)
        {
            return null;
        }

        var at = 0;
        bool Next(params ReadOnlySpan<char> signs) => at < side.Length && signs.Contains(side[at]);
        static (decimal X, decimal Y, decimal Alone)? Within(decimal x, decimal y, decimal alone) =>
            Math.Abs(x) <= Large && Math.Abs(y) <= Large && Math.Abs(alone) <= Large ? (x, y, alone) : null;
        static (decimal X, decimal Y, decimal Alone)? Times((decimal X, decimal Y, decimal Alone) each, decimal by) => Within(each.X * by, each.Y * by, each.Alone * by);

        (decimal X, decimal Y, decimal Alone)? Factor()
        {
            if (Next('-', '+'))
            {
                var sign = side[at++] == '-' ? -1 : 1;
                return Factor() is { } signed ? Times(signed, sign) : null;
            }

            if (Next('('))
            {
                at++;
                var inner = Sum();
                return inner is not null && at < side.Length && side[at++] == ')' ? inner : null;
            }

            if (Next(one, other))
            {
                return side[at++] == one ? (1, 0, 0) : (0, 1, 0);
            }

            var number = LetterNumber().Match(side, at);
            at += number.Length;
            return number.Success && decimal.TryParse(number.Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var alone) ? Within(0, 0, alone) : null;
        }

        (decimal X, decimal Y, decimal Alone)? Chain()
        {
            var value = Factor();
            while (value is { } first && at < side.Length && !Next('+', '-', ')'))
            {
                var divide = Next('÷', '/');
                at += divide || Next('·') ? 1 : 0;
                value = Factor() is not { } next ? null
                    : divide ? (next.X == 0 && next.Y == 0 && next.Alone != 0 ? Within(first.X / next.Alone, first.Y / next.Alone, first.Alone / next.Alone) : null)
                    : next.X == 0 && next.Y == 0 ? Times(first, next.Alone)
                    : first.X == 0 && first.Y == 0 ? Times(next, first.Alone)
                    : null;
            }

            return value;
        }

        (decimal X, decimal Y, decimal Alone)? Sum()
        {
            var value = Chain();
            while (value is { } first && Next('+', '-'))
            {
                var sign = side[at++] == '-' ? -1 : 1;
                value = Chain() is { } next ? Within(first.X + (sign * next.X), first.Y + (sign * next.Y), first.Alone + (sign * next.Alone)) : null;
            }

            return value;
        }

        try
        {
            return Sum() is { } value && at == side.Length ? value : null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"\G[0-9]+(?:\.[0-9]+)?(?![0-9.])", RegexOptions.CultureInvariant)]
    private static partial Regex LetterNumber();

    /// <summary>A letter that is not part of a command, also when it is multiplied by the next, as in xy.</summary>
    [GeneratedRegex(@"(?<!\\[a-z]*)[a-z]", RegexOptions.CultureInvariant)]
    private static partial Regex Letter();

    /// <summary>What stands between two equations in one expression: a word, an arrow, a new line, a semicolon, or a comma with a space.</summary>
    [GeneratedRegex(@"\\text\{[^}]*\}|\\q?quad|\\to(?![a-z])|\\\\|&|\\(?:begin|end)\{[a-z*]+\}|(?<!\\)(?:;|,\s)(?![^()]*\))", RegexOptions.CultureInvariant)]
    private static partial Regex PairSeparator();

    /// <summary>
    /// A comma without a space between two equations: it follows a letter or a bracket, or an equals sign with a letter before it comes
    /// on both sides, so that <c>x = 1,5</c> is one equation (PR 175 review). A number before it may have a decimal comma of its own.
    /// </summary>
    [GeneratedRegex(@"(?:(?<=[A-Za-z)]),|(?<==[^,=]*(?:,[0-9]+)?),(?=[^,=}]*(?<![\\A-Za-z])[A-Za-z](?![A-Za-z])[^=]*=))(?![^()]*\))", RegexOptions.CultureInvariant)]
    private static partial Regex PairComma();

    /// <summary>
    /// Adding two-digit numbers (specs/094 FR-004): the lesson writes the addition in either order with the sum in one equality; or a
    /// visual shows the addition. The tens and the ones added by themselves do not show the sum.
    /// </summary>
    private static DisclosureDecision ForTwoDigitSum(LessonFacts facts, int a, int b) =>
        Written(facts, [Text($"{a}+{b}"), Text($"{b}+{a}")], TwoDigitSum.Answer(a, b))
            ? new DisclosureDecision(true, DisclosureSource.Expression)
            : new[] { ForIntegers(facts, a, b, difference: false), ForIntegers(facts, b, a, difference: false) }.FirstOrDefault(d => d.Discloses) ?? DisclosureDecision.No; // an explorer walks from its start only

    /// <summary>
    /// Whether a visual writes the sum <c>a + b</c>, in either order, whatever its own question is (PR 177 review): on a number line, by way
    /// of ten, with the tens and ones, for like terms or two equations, for the two known values of a mean, for the squares on two sides of a right triangle, for a sequence that rises, for the two parts of a product or of a division, or last in <c>a + m · n</c> or <c>m · n + a</c>. An
    /// explorer walks from its start only, so it keeps the order.
    /// </summary>
    private static bool Adds(LessonVisual visual, int a, int b)
    {
        bool Shown(int one, int other) => (one, other) == (a, b) || (other, one) == (a, b);
        return AddsLikeTerms(visual, a, b) || AddsTensAndOnes(visual, a, b)
            || (visual.Type == QuestionForms.Hypotenuse && (Attribute(visual, "a"), Attribute(visual, "b")) is var (across, up) && RightTriangle.Hypotenuse(across, up) is not null && Shown(across * across, up * up))
            || (visual.Type == QuestionForms.NumberSequence && (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "d")) is var (term, next, position)
                && NumberSequence.Supports(term, next, Attribute(visual, "c"), position) && next > term && Shown(term, NumberSequence.Moved(term, next, position)))
            || (visual.Type is "number-line-sum" or "make-ten" && Shown(Attribute(visual, "a"), Attribute(visual, "b")))
            || Explores(visual, a, b, a + (long)b)
            || (visual.Type == QuestionForms.MeanMissing && (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c")) is var (mean, known, last) && MeanMissing.Supports(mean, known, last) && Shown(known, last))
            || (PartsAndMore(visual) is var (each, count, more) && Shown(each * count, more))
            || (visual.Type == QuestionForms.PlusTimes && Order(visual) is var (start, one, other) && Shown(start, one * other))
            || (visual.Type == QuestionForms.BracketsTimes && Order(visual) is var (left, right, _) && Shown(left, right))
            || (visual.Type == QuestionForms.TwoDigitProduct && (Attribute(visual, "a"), Attribute(visual, "b")) is var (number, times) && TwoDigitProduct.Supports(number, times) && Shown(TwoDigitProduct.Tens(number, times), TwoDigitProduct.Ones(number, times)))
            || (visual.Type == QuestionForms.TwoDigitQuotient && (Attribute(visual, "a"), Attribute(visual, "b")) is var (whole, by) && TwoDigitQuotient.Supports(whole, by)
                && (TwoDigitQuotient.Tens(whole, by), TwoDigitQuotient.Ones(whole, by)) is var (tens, ones) && (Shown(tens, ones) || Shown(tens * by, ones * by)));
    }

    /// <summary>Whether a visual writes the difference <c>a − b</c>, whatever its own question is: on a number line, with counters taken away, by jumps back, for like terms or two equations, or last in <c>a − m · n</c>.</summary>
    private static bool Subtracts(LessonVisual visual, int a, int b) =>
        SubtractsLikeTerms(visual, a, b) || Difference(visual) == (a, b) || TakesAway(visual, a, b) || JumpsBack(visual, a, b) || Explores(visual, a, b, a - (long)b)
        || (visual.Type == "number-line-difference" && Attribute(visual, "a") == a && Attribute(visual, "b") == b)
        || (visual.Type == QuestionForms.MinusTimes && Order(visual) is var (start, one, other) && (start, one * other) == (a, b));

    /// <summary>
    /// The subtraction a visual writes on its way: the known values from the total of a mean, the smallest number from the largest, a
    /// discount from a price, a side from half the perimeter, the square on a side of a right triangle, a sequence that falls, one price from another, the known angles from all those of a polygon or another figure, or what the whole groups take from the number divided.
    /// </summary>
    private static (int From, int Taken)? Difference(LessonVisual visual)
    {
        var (a, b, c, d) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c"), Attribute(visual, "d"));
        return visual.Type switch
        {
            QuestionForms.MeanMissing when MeanMissing.Supports(a, b, c) => (MeanMissing.Total(a), MeanMissing.Known(b, c)),
            QuestionForms.DataRange when DataRange.Supports(a, b, c, d) => (DataRange.High(a, b, c, d), DataRange.Low(a, b, c, d)),
            QuestionForms.Discount when Discount.Supports(a, b) => (a, Discount.Cut(a, b)),
            QuestionForms.PerimeterSide when PerimeterSide.Supports(a, b) => (PerimeterSide.Half(a), b),
            QuestionForms.Leg when RightTriangle.Leg(a, b) is not null => (b * b, a * a),
            QuestionForms.NumberSequence when NumberSequence.Supports(a, b, c, d) && b < a => (a, NumberSequence.Moved(a, b, d)),
            QuestionForms.CutPercent when CutPercent.Supports(a, b) => (a, b),
            QuestionForms.RisePercent when RisePercent.Supports(a, b) => (b, a),
            QuestionForms.PolygonAngles when b > PolygonAngles.AskEach && PolygonAngles.Supports(a, b) => (PolygonAngles.Sum(a), b),
            QuestionForms.MissingAngle when Angles.Supports(a, b, c) => (Angles.Total(c), a + b),
            _ when Groups(visual) is var (whole, by) => (whole, whole - (whole % by)),
            _ => null,
        };
    }

    /// <summary>Whether a learner can walk <c>b</c> steps from <c>a</c> to <paramref name="end"/> on a number-line explorer, which writes it as a sum or a difference.</summary>
    private static bool Explores(LessonVisual visual, int a, int b, long end) =>
        visual.Type == "number-line-explorer" && b > 0 && Attribute(visual, "start") == a && end is >= NumberLineExplorer.Min and <= NumberLineExplorer.Max;

    /// <summary>
    /// The divisions a visual writes without the product that checks them (PR 178-187 reviews): the constant of a line by its slope, the
    /// rectangle around a triangle and the perimeter of a rectangle by 2, and a distance by an odd number of half hours. 6 : 2 = 3 does
    /// not show 6 : 3.
    /// </summary>
    private static (int Whole, int By)[] Divisions(LessonVisual visual)
    {
        var (a, b) = (Attribute(visual, "a"), Attribute(visual, "b"));
        return visual.Type switch
        {
            QuestionForms.LineZero when LineZero.Supports(a, b) && a > 0 && b < 0 => [(-b, a)], // the others divide by or into a negative number
            QuestionForms.PyramidVolume when Pyramid.Supports(a, b, Attribute(visual, "c")) => [(Pyramid.Box(a, b, Attribute(visual, "c")), 3)], // specs/107
            QuestionForms.TriangleArea when TriangleArea.Supports(a, b) => [(TriangleArea.Rectangle(a, b), 2)],
            QuestionForms.PerimeterSide when PerimeterSide.Supports(a, b) => [(a, 2)],
            QuestionForms.PercentWhole when PercentWhole.Supports(a, b) && PercentWhole.Top(b) > 1 => [(a, PercentWhole.Top(b))], // one part of those known
            QuestionForms.TravelSpeed when TravelSpeed.Supports(a, b) && b % 2 != 0 => [(a, b)],
            _ => [],
        };
    }

    /// <summary>
    /// The products a visual writes: those of the tens, of the ones, and of the whole number when a two-digit number is multiplied
    /// (specs/096); that of the whole groups when a number is divided (specs/097), when a mixed number is made a fraction, or when a value is put in for a letter; how far something goes; the same three, as divisions, when a larger number is divided (specs/098); two sides and how many times as long they are in a similar triangle (specs/099); the whole and the four parts of two two-digit numbers (specs/100); the draws for each ball, times all the balls and times the red ones (specs/101); the triangles of a polygon, and its equal angles (specs/102); the seconds of an hour, and the metres in one (specs/103); one part of the whole found from a percentage, times all; how far a sequence moves; the sum of three numbers from their mean, a price for several from the price of one, the shares of a ratio, and a distance from whole hours; or the one in the order of operations.
    /// </summary>
    private static (int One, int Other)[] ProductFacts(LessonVisual visual)
    {
        if (visual.Type == QuestionForms.TwoDigitProduct)
        {
            var (a, b) = (Attribute(visual, "a"), Attribute(visual, "b"));
            return TwoDigitProduct.Supports(a, b) ? [(a, b), (a - (a % 10), b), (a % 10, b)] : [];
        }

        if (visual.Type is QuestionForms.Mean or QuestionForms.MeanMissing or QuestionForms.UnitRate or QuestionForms.RatioShare or QuestionForms.TravelSpeed)
        {
            var (a, b, c) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c"));
            return visual.Type switch
            {
                QuestionForms.Mean => Mean.Supports(a, b, c) ? [(3, Mean.Answer(a, b, c))] : [],
                QuestionForms.MeanMissing => MeanMissing.Supports(a, b, c) ? [(3, a)] : [],
                QuestionForms.UnitRate => UnitRate.Supports(a, b, c) ? [(a, UnitRate.One(a, b)), (c, UnitRate.One(a, b))] : [],
                QuestionForms.RatioShare => RatioShare.Supports(a, b, c) ? [(a + b, RatioShare.Part(a, b, c)), (a, RatioShare.Part(a, b, c))] : [],
                _ => !TravelSpeed.Supports(a, b) ? []
                    : b % 2 == 0 ? [(b / 2, TravelSpeed.Answer(a, b))]
                    : [(a / b, 2)], // half an hour, and then an hour
            };
        }

        if (visual.Type is QuestionForms.DecimalProduct or QuestionForms.GridArea or QuestionForms.SideArea or QuestionForms.Hypotenuse or QuestionForms.Leg or QuestionForms.TimeUnit
            or QuestionForms.TriangleArea or QuestionForms.ParallelogramArea or QuestionForms.LArea or QuestionForms.SquareNumber or QuestionForms.FractionOf or QuestionForms.PercentOf)
        {
            // What the steps write: for a right triangle the squares on its sides, and for a share one part times all and times those taken (specs/100).
            var (a, b, c) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c"));
            return visual.Type switch
            {
                QuestionForms.DecimalProduct => DecimalProduct.Supports(a, b) ? [(DecimalProduct.Rows(a), DecimalProduct.Columns(b))] : [],
                QuestionForms.TimeUnit => TimeUnits.Supports(a, b, c) ? [(Math.Min(a, TimeUnits.Answer(a, b, c)), TimeUnits.Factor(b, c))] : [],
                QuestionForms.Hypotenuse => RightTriangle.Hypotenuse(a, b) is int longest ? [(a, a), (b, b), (longest, longest)] : [],
                QuestionForms.Leg => RightTriangle.Leg(a, b) is int leg ? [(a, a), (b, b), (leg, leg)] : [],
                QuestionForms.TriangleArea => TriangleArea.Supports(a, b) ? [(a, b)] : [],
                QuestionForms.ParallelogramArea => ParallelogramArea.Supports(a, b) ? [(a, b)] : [],
                QuestionForms.LArea => LShapeOf(visual) is var (wide, high, cutWide, cutHigh) && LShapeFigure.Cut(wide, high, cutWide, cutHigh) is var (bottom, top) ? [(bottom.Width, bottom.Height), (top.Width, top.Height)] : [],
                QuestionForms.SquareNumber => [(a, a)],
                QuestionForms.FractionOf => b > 0 && c % b == 0 ? [(b, c / b), (a, c / b)] : [],
                QuestionForms.PercentOf => a > 0 && PercentParts.Of(a) is var (taken, all) && b % all == 0 ? [(all, b / all), (taken, b / all)] : [],
                _ => [(a, b)],
            };
        }

        if (visual.Type == QuestionForms.PercentWhole)
        {
            var (a, b) = (Attribute(visual, "a"), Attribute(visual, "b"));
            return PercentWhole.Supports(a, b) ? [(PercentWhole.Bottom(b), PercentWhole.Each(a, b))] : [];
        }

        if (visual.Type == QuestionForms.NumberSequence)
        {
            var (a, b, d) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "d"));
            return NumberSequence.Supports(a, b, Attribute(visual, "c"), d) ? [(NumberSequence.Steps(d), NumberSequence.Size(a, b))] : [];
        }

        if (visual.Type == QuestionForms.SpeedUnit)
        {
            var (a, b) = (Attribute(visual, "a"), Attribute(visual, "b"));
            return !SpeedUnit.Supports(a, b) ? []
                : b == SpeedUnit.ToKilometres ? [(60, 60), (a, SpeedUnit.Seconds)]
                : SpeedUnit.Answer(a, b) % DecimalSum.One == 0 ? [(60, 60), (a, 1000), (SpeedUnit.Answer(a, b) / DecimalSum.One, SpeedUnit.Seconds)]
                : [(60, 60), (a, 1000)];
        }

        if (visual.Type == QuestionForms.PyramidVolume)
        {
            var (a, b, c) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c"));
            return Pyramid.Supports(a, b, c) ? [(a, b), (Pyramid.Base(a, b), c)] : []; // the base, and the box around it (specs/107)
        }

        if (AreaUnitOf(visual) is var (from, to, large, _))
        {
            var side = LengthUnits.Factor(from, to);
            return [(AreaUnits.Drawn, AreaUnits.Drawn), (side, side), (large, side * side)]; // the squares drawn, in one of the larger, and in all of them (specs/106)
        }

        if (visual.Type == QuestionForms.PolygonAngles)
        {
            var (a, b) = (Attribute(visual, "a"), Attribute(visual, "b"));
            return !PolygonAngles.Supports(a, b) ? []
                : b == PolygonAngles.AskEach ? [(PolygonAngles.Triangles(a), 180), (a, PolygonAngles.Answer(a, b))]
                : [(PolygonAngles.Triangles(a), 180)];
        }

        if (visual.Type == QuestionForms.ExpectedCount)
        {
            var (a, b, c) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c"));
            return ExpectedCount.Supports(a, b, c) ? [(a + b, ExpectedCount.Each(a, b, c)), (a, ExpectedCount.Each(a, b, c))] : [];
        }

        if (visual.Type == QuestionForms.LongProduct)
        {
            var (a, b) = (Attribute(visual, "a"), Attribute(visual, "b"));
            var (m, n, k, l) = LongProduct.Split(a, b);
            return LongProduct.Supports(a, b) ? [(a, b), (m, k), (n, k), (m, l), (n, l)] : [];
        }

        if (visual.Type == QuestionForms.SimilarTriangles)
        {
            // The sides of the smaller triangle, each with the number of times; 1.5 is no product of whole numbers.
            var (a, b, c) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c"));
            return SimilarTriangles.Answer(a, b, c) is int x && Math.Max(a, c) % Math.Min(a, c) == 0
                ? [(Math.Min(a, c), Math.Max(a, c) / Math.Min(a, c)), (Math.Min(b, x), Math.Max(b, x) / Math.Min(b, x))]
                : [];
        }

        if (visual.Type == QuestionForms.TwoDigitQuotient)
        {
            var (a, b) = (Attribute(visual, "a"), Attribute(visual, "b"));
            return TwoDigitQuotient.Supports(a, b) ? [(TwoDigitQuotient.Answer(a, b), b), (TwoDigitQuotient.Tens(a, b), b), (TwoDigitQuotient.Ones(a, b), b)] : [];
        }

        if (Groups(visual) is var (whole, by))
        {
            return [(whole / by, by)];
        }

        if (PartsAndMore(visual) is var (each, count, _))
        {
            return [(each, count)];
        }

        if (visual.Type == QuestionForms.Distance)
        {
            var (speed, hours) = (Attribute(visual, "a"), Attribute(visual, "b"));
            return Distance.Supports(speed, hours) ? [(speed, hours)] : [];
        }

        return Order(visual) is not var (start, one, other) ? [] : visual.Type == QuestionForms.BracketsTimes ? [(start + one, other)] : [(one, other)];
    }

    /// <summary>The numbers of a visual on the order of operations that can be shown.</summary>
    private static (int A, int B, int C)? Order(LessonVisual visual) =>
        (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c")) is var (a, b, c) && OrderOfOperations.Supports(visual.Type, a, b, c) ? (a, b, c) : null;

    /// <summary>Whether a visual of adding two-digit numbers shows <c>a + b</c>, in either order: the numbers, their tens, their ones, or the two sums of these.</summary>
    private static bool AddsTensAndOnes(LessonVisual visual, int a, int b)
    {
        if (visual.Type != QuestionForms.TwoDigitSum || !visual.Attributes.TryGetValue("a", out var first) || !visual.Attributes.TryGetValue("b", out var second) || !TwoDigitSum.Supports(first, second))
        {
            return false;
        }

        (int, int)[] shown = [(first, second), (first - (first % 10), second - (second % 10)), (first % 10, second % 10), (TwoDigitSum.Tens(first, second), TwoDigitSum.Ones(first, second))];
        return shown.Contains((a, b)) || shown.Contains((b, a));
    }

    /// <summary>
    /// One and a half times <c>b</c> (specs/099 FR-004), written with a decimal, <c>10 · 1,5 = 15</c>, or a fraction; or in a visual of
    /// triangles where the second is that much larger and either side is <c>b</c>, or of the two multiplied as decimals.
    /// </summary>
    private static DisclosureDecision ForHalfMore(LessonFacts facts, int b, int x)
    {
        if (WritesProduct(facts, b, 1.5m) || Written(facts, [Text($"{b}·3/2"), Text($"3/2·{b}")], x))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v =>
        {
            var (va, vb, vc) = (Attribute(v, "a"), Attribute(v, "b"), Attribute(v, "c"));
            return v.Type == QuestionForms.SimilarTriangles ? SimilarTriangles.Supports(va, vb, vc) && 2 * vc == 3 * va && (va == b || vb == b)
                : ((v.Type == QuestionForms.DecimalProduct && DecimalProduct.Supports(va, vb)) || (v.Type == QuestionForms.DecimalShift && DecimalShift.Supports(va, vb)))
                    && ((va, vb) == (150, b * DecimalSum.One) || (va, vb) == (b * DecimalSum.One, 150));
        });
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// A side of a similar triangle (specs/099 FR-004): a visual of the same triangles; the last calculation with its result, as
    /// 6 · 3 = 18, written or in a visual; or the two ratios written as equal, as 18/6 = 12/4, or the other way up.
    /// </summary>
    private static DisclosureDecision ForSimilar(LessonFacts facts, int a, int b, int c)
    {
        var x = b * c / a;
        if (facts.Visuals.Any(v => v.Type == QuestionForms.SimilarTriangles && (Attribute(v, "a"), Attribute(v, "b"), Attribute(v, "c")) == (a, b, c)))
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        bool Equal(int top, int under, int other, int below) => facts.Expressions.Any(e =>
        {
            var parts = e.Normalized.Split('=');
            bool Has(int over, int down) => parts.Contains(Text($"{over}/{down}"), StringComparer.Ordinal) || parts.Contains(Text($"{over}÷{down}"), StringComparer.Ordinal);
            return Has(top, under) && Has(other, below);
        });

        if (Equal(x, b, c, a) || Equal(b, x, a, c) || Equal(x, c, b, a) || Equal(c, x, a, b))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return c < a ? ForQuotient(facts, b, a / c) : c % a == 0 ? ForTimes(facts, b, c / a) : ForHalfMore(facts, b, x);
    }

    /// <summary>
    /// What is left over in a division (specs/097 FR-004): a visual of the same division; the groups and the remainder written together,
    /// as 17 = 3 · 5 + 2; or what the groups take subtracted from the whole, written or in a visual.
    /// </summary>
    private static DisclosureDecision ForRemainder(LessonFacts facts, int a, int b)
    {
        var (times, used, x) = (DivisionRemainder.Times(a, b), DivisionRemainder.Used(a, b), DivisionRemainder.Answer(a, b));
        var subtracted = ForDifference(facts, a, used);
        if (subtracted.Where == DisclosureSource.Expression
            || Written(facts, [Text($"{times}·{b}+{x}"), Text($"{b}·{times}+{x}"), Text($"{x}+{times}·{b}"), Text($"{x}+{b}·{times}")], a)
            || Written(facts, [Text($"{a}-{times}·{b}"), Text($"{a}-{b}·{times}")], x))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return facts.Visuals.Any(v => Groups(v) == (a, b) || PartsLeft(v) == (a, b)) ? new DisclosureDecision(true, DisclosureSource.Visual) : subtracted;
    }

    /// <summary>
    /// The equal parts a visual of a division by a fraction groups, and how many a group takes, when some are left over: 9 thirds in pairs
    /// for 3 : 2/3 (PR 180 review). It says how many are left, but writes neither the product nor the difference.
    /// </summary>
    private static (int Whole, int By)? PartsLeft(LessonVisual visual)
    {
        var (a, b, c, d) = (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c"), Attribute(visual, "d"));
        if (visual.Type == QuestionForms.WholeByFraction)
        {
            return WholeByFraction.Supports(a, b, c) && !WholeByFraction.Fits(a, b, c) ? (a * c, b) : null;
        }

        return visual.Type == QuestionForms.FractionQuotient && FractionQuotient.Supports(a, b, c, d) && UnlikeFractions.Rewritten(a, b, c, d) is var (_, first, second) && first % second != 0
            ? (first, second)
            : null;
    }

    /// <summary>The numbers of a visual that ends with <c>m · n + a</c>: a mixed number made a fraction, as 3 · 5 + 2 = 17, or a value put in for a letter.</summary>
    private static (int Each, int Count, int More)? PartsAndMore(LessonVisual visual) =>
        (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c")) is var (a, b, c)
        && ((visual.Type == QuestionForms.MixedFraction && MixedFraction.Supports(a, b, c)) || (visual.Type == QuestionForms.Substitution && Substitution.Supports(a, b, c)))
            ? (a, c, b)
            : null;

    /// <summary>The numbers of a visual that splits <c>a</c> into groups of <c>b</c> and writes what is left over: a division with a remainder, or a fraction as a mixed number.</summary>
    private static (int Whole, int By)? Groups(LessonVisual visual) =>
        (Attribute(visual, "a"), Attribute(visual, "b")) is var (a, b)
        && ((visual.Type == QuestionForms.DivisionRemainder && DivisionRemainder.Supports(a, b)) || (visual.Type == QuestionForms.FractionMixed && FractionMixed.Supports(a, b)))
            ? (a, b)
            : null;

    /// <summary>
    /// Subtraction within 20 (specs/093 FR-004), and of two-digit numbers (specs/095 FR-004): the lesson writes the subtraction and what is left in one equality, in either order;
    /// or the addition that checks it, as 8 + 5 = 13 for 13 − 5; or has a visual that shows the subtraction.
    /// </summary>
    private static DisclosureDecision ForDifference(LessonFacts facts, int a, int b)
    {
        var x = a - b;
        return Written(facts, [Text($"{a}-{b}"), Text($"{a}-({b})")], x) || Written(facts, [Text($"{x}+{b}"), Text($"{b}+{x}")], a)
            ? new DisclosureDecision(true, DisclosureSource.Expression)
            : new[] { ForIntegers(facts, a, b, difference: true), ForIntegers(facts, x, b, difference: false), ForIntegers(facts, b, x, difference: false) }.FirstOrDefault(d => d.Discloses) is { } shown ? shown : ForSum(facts, x, b);
    }

    /// <summary>
    /// Whether a visual of subtracting two-digit numbers shows <c>a − b</c>: the one it is about, or on the way its tens taken away, and
    /// then its ones, at once or by way of whole tens; and how many of the ones are left to take away then.
    /// </summary>
    private static bool JumpsBack(LessonVisual visual, int a, int b)
    {
        if (visual.Type != QuestionForms.TwoDigitDifference || !visual.Attributes.TryGetValue("a", out var from) || !visual.Attributes.TryGetValue("b", out var taken) || !TwoDigitDifference.Supports(from, taken))
        {
            return false;
        }

        var (low, ones, down, missing) = (TwoDigitDifference.WithoutTens(from, taken), taken % 10, from % 10, TwoDigitDifference.Missing(from, taken));
        return (a, b) == (from, taken) || (a, b) == (from, taken - ones)
            || (missing == 0 || down == 0 ? (a, b) == (low, ones) : (a, b) == (low, down) || (a, b) == (low - down, missing) || (a, b) == (ones, down));
    }

    /// <summary>Whether a visual of a subtraction within 20 shows <c>a − b</c>: the one it is about, or on the way across ten, down to ten, how many are left to take away, and the last one from ten.</summary>
    private static bool TakesAway(LessonVisual visual, int a, int b) =>
        visual.Type == QuestionForms.TakeAway && visual.Attributes.TryGetValue("a", out var from) && visual.Attributes.TryGetValue("b", out var taken) && TakeAway.Supports(from, taken)
        && ((from, taken) == (a, b) || (TakeAway.OverTen(from, taken) is > 0 and var over && ((from, over) == (a, b) || (taken, over) == (a, b) || (a, TakeAway.Rest(from, taken)) == (10, b))));

    /// <summary>
    /// Like terms (specs/087 FR-004): the lesson writes the same two terms, in either order, of any letter, and with any numbers
    /// without one, and what they come to in the same equality; or the same calculation with the numbers before the letter alone; or
    /// has a visual of the same two terms. The number without a letter does not change the answer.
    /// </summary>
    private static DisclosureDecision ForLikeTerms(LessonFacts facts, int a, int c)
    {
        var x = LikeTerms.Answer(a, c);
        if (facts.Expressions.Any(e => e.Normalized.Split('=').Select(LetterTerms).ToArray() is var sides
            && sides.Any(terms => terms is [var one, var other] && one.Letter == other.Letter && ((one.Number, other.Number) == (a, c) || (one.Number, other.Number) == (c, a))
                && sides.Any(collected => collected is [var all] && all == (one.Letter, x)))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        string[] numbers = c < 0 ? [Text($"{a}-{-c}"), Text($"{c}+{a}"), Text($"{a}+({c})")] : [Text($"{a}+{c}"), Text($"{c}+{a}")];
        if (Written(facts, numbers, x))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return facts.Visuals.Any(v => (LikeTermsOf(v) is var (first, last) && ((first, last) == (a, c) || (first, last) == (c, a))) || Adds(v, a, c) || Adds(v, c, a) || (c < 0 && Subtracts(v, a, -c)))
            ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>The numbers before x that a visual of like terms, or of two equations (specs/092), collects, the last negative when it is subtracted; null for any other visual.</summary>
    private static (int First, int Last)? LikeTermsOf(LessonVisual visual) =>
        PairOf(visual) is var (one, other, _, _) ? (one, -other)
        : visual.Type == QuestionForms.LikeTerms && visual.Attributes.TryGetValue("a", out var a) && visual.Attributes.TryGetValue("b", out var b) && visual.Attributes.TryGetValue("c", out var c)
        && LikeTerms.Supports(a, b, c) ? (a, c) : null;

    /// <summary>Whether a like-terms visual works out <c>a + b</c>, as 3 + 5 = 8 for 3x + 4 + 5x, on its last step (PR 170 review).</summary>
    private static bool AddsLikeTerms(LessonVisual visual, int a, int b) =>
        (LikeTermsOf(visual) is var (first, last) && last > 0 && ((first, last) == (a, b) || (first, last) == (b, a)))
        || (PairOf(visual) is var (_, second, upper, lower) && second < 0 && ((upper, lower) == (a, b) || (upper, lower) == (b, a))); // the totals of two equations (specs/092)

    /// <summary>Whether a like-terms visual works out <c>a − b</c>, as 2 − 6 = −4 for 2x + 3 − 6x, on its last step.</summary>
    private static bool SubtractsLikeTerms(LessonVisual visual, int a, int b) => (LikeTermsOf(visual) is var (first, last) && last < 0 && (first, -last) == (a, b))
        || (PairOf(visual) is var (_, second, upper, lower) && second > 0 && (upper, lower) == (a, b));

    /// <summary>
    /// The terms with a letter in an expression, with the number before each, as 3x and −5x in 3x + 4 − 5x, also written with
    /// brackets, (3 − 5)x + 4 or (3x − 5x) + 4; x alone is 1x. Null for anything else, as a power or two letters multiplied (PR 170 review).
    /// </summary>
    private static List<(char Letter, long Number)>? LetterTerms(string side)
    {
        return AllTerms(side)?.FindAll(term => term.Letter != NoLetter);
    }

    /// <summary>The terms of an expression, those without a letter too.</summary>
    private static List<(char Letter, long Number)>? AllTerms(string side)
    {
        var text = side.Replace("\\Delta", "Δ", StringComparison.Ordinal).Replace("\\pi", "π", StringComparison.Ordinal);
        var at = 0;
        return Terms(text, ref at, 0) is { } terms && at == text.Length ? terms : null;
    }

    private const char NoLetter = '1';

    /// <summary>Terms with a plus or a minus between, up to the end of the text or of the bracket. A minus before a bracket turns every sign in it.</summary>
    private static List<(char Letter, long Number)>? Terms(string text, ref int at, int depth)
    {
        List<(char Letter, long Number)> all = [];
        while (true)
        {
            var sign = 1;
            var signs = 0;
            for (; at < text.Length && text[at] is '+' or '-'; at++, signs++)
            {
                sign = text[at] == '-' ? -sign : sign;
            }

            if (Product(text, ref at, depth) is not { } product || (all.Count > 0 && signs == 0))
            {
                return null;
            }

            all.AddRange(product.Select(term => (term.Letter, sign * term.Number)));
            if (at == text.Length || text[at] == ')')
            {
                return all.Count > MostTerms ? null : all;
            }
        }
    }

    /// <summary>The most terms, and the most brackets inside each other, that are read. No lesson comes near them.</summary>
    private const int MostTerms = 40;

    /// <summary>Numbers, letters, and brackets multiplied, with or without a sign between, multiplied out.</summary>
    private static List<(char Letter, long Number)>? Product(string text, ref int at, int depth)
    {
        List<(char Letter, long Number)>? product = null;
        for (var times = true; at < text.Length && text[at] is not ('+' or '-' or ')'); times = false)
        {
            if (product is not null && text[at] == '·')
            {
                times = true;
                at++;
            }

            List<(char Letter, long Number)>? factor = null;
            var digits = text.AsSpan(at).IndexOfAnyExceptInRange('0', '9') is var end && end < 0 ? text.Length - at : end;
            if (digits is > 0 and <= 4 && times)
            {
                factor = [(NoLetter, int.Parse(text.AsSpan(at, digits), CultureInfo.InvariantCulture))];
                at += digits;
            }
            else if (at < text.Length && (char.IsAsciiLetter(text[at]) || text[at] is 'Δ' or 'π'))
            {
                factor = [(text[at++], 1)];
            }
            else if (at < text.Length && text[at] == '(' && depth < MostTerms)
            {
                at++;
                factor = Terms(text, ref at, depth + 1);
                at++; // the closing bracket, or past the end when it is missing
            }

            if (factor is null || at > text.Length || (product is not null && product.Exists(one => one.Letter != NoLetter) && factor.Exists(one => one.Letter != NoLetter)))
            {
                return null;
            }

            product = product is null ? factor : [.. from one in product from other in factor select (one.Letter == NoLetter ? other.Letter : one.Letter, one.Number * other.Number)];
            if (product.Count > MostTerms)
            {
                return null;
            }
        }

        return product;
    }

    /// <summary>
    /// A number in standard form (specs/086 FR-004): the lesson writes the number in front times the power of 10, or times or over
    /// 10 as many times, and the number written out in the same equality; or has a visual whose ladder passes the number. That
    /// answers both the number and its exponent.
    /// </summary>
    private static DisclosureDecision ForStandardForm(LessonFacts facts, int a, int b)
    {
        var (front, value) = (a / 10m, StandardForm.Value(a, b));
        static bool IsTens(decimal n) => n is 10 or 100 or 1000 or 10_000 or 100_000 or 1_000_000 or 10_000_000 or 100_000_000 or 0.1m or 0.01m or 0.001m or 0.0001m or 0.00001m;
        if (facts.Expressions.Any(e => Bracketed(PowersOfTen(Raised(e.Source))).Split('=').Select(Calculated).ToArray() is var sides
            && sides.Any(side => side is var (worth, numbers) && worth == value && numbers.Length > 1 && numbers.Contains(front) && numbers.Count(IsTens) == numbers.Length - 1)
            && sides.Any(side => side is var (worth, numbers) && worth == value && numbers.Length == 1)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return facts.Visuals.Any(v => StandardFormOf(v) is var (tenths, exponent) && tenths == a && StandardForm.Passes(exponent, b)) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>The tenths in front and the exponent that a visual of standard form shows, if it can be shown.</summary>
    private static (int Tenths, int Exponent)? StandardFormOf(LessonVisual v) =>
        v.Type == QuestionForms.StandardForm && Attribute(v, "a") is int a && Attribute(v, "b") is int b && Attribute(v, "c") is int c && StandardForm.Supports(a, b, c) ? (a, b) : null;

    /// <summary>Powers of 10 written out: 10^{3} is 1000, and 10^{-3} is 0.001. Larger ones are left, and match nothing.</summary>
    private static string PowersOfTen(string source) => PowerOfTen().Replace(source.Replace('−', '-').Replace('–', '-'), match =>
        int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture) is >= -9 and <= 9 and var n ? StandardForm.PowerOfTen(n).ToString("0.#########", CultureInfo.InvariantCulture) : match.Value);

    [GeneratedRegex(@"(?<![0-9.,])10\s*\^\s*(?:\{\s*(?<n>-?[0-9]{1,3})\s*\}|(?<n>[0-9]{1,3}))", RegexOptions.CultureInvariant)]
    private static partial Regex PowerOfTen();

    /// <summary>A square or a cube as a product, so 6² · 9 has the numbers 6, 6, and 9 (specs/107).</summary>
    private static string PowersOut(string source) => SquareOrCube().Replace(Raised(source), match =>
        "(" + string.Join(" \\cdot ", Enumerable.Repeat(match.Groups[1].Value, match.Groups["n"].Value == "3" ? 3 : 2)) + ")");

    [GeneratedRegex(@"(?<![0-9.,])([0-9]+)\s*\^\s*(?:(?<n>[23])(?![0-9])|\{\s*(?<n>[23])\s*\})", RegexOptions.CultureInvariant)]
    private static partial Regex SquareOrCube();

    /// <summary>Raised digits, and a raised minus sign, as an exponent in braces: 10⁻³ is 10^{-3}.</summary>
    private static string Raised(string source) => RaisedDigits().Replace(source, match =>
        "^{" + string.Concat(match.Value.Select(digit => digit == '⁻' ? "-" : "⁰¹²³⁴⁵⁶⁷⁸⁹".IndexOf(digit, StringComparison.Ordinal).ToString(CultureInfo.InvariantCulture))) + "}");

    /// <summary>
    /// Powers of the same base multiplied or divided (specs/085 FR-004): the lesson writes two powers with the same exponents
    /// multiplied, or one divided by the other, as one power, whatever the base; or adds or subtracts the same exponents; or has a
    /// visual of either.
    /// </summary>
    private static DisclosureDecision ForPowerRule(LessonFacts facts, int b, int c)
    {
        var (one, other, all) = Exponents(b, c);
        bool Same((int One, int Other, int All)? f) => f == (one, other, all) || f == (other, one, all);
        if (facts.Expressions.Any(e => PowerFacts(e.Source).Any(f => Same(f)))
            || Written(facts, [Text($"{one}+{other}"), Text($"{other}+{one}")], all) || Written(facts, [Text($"{all}-{one}")], other) || Written(facts, [Text($"{all}-{other}")], one))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.PowerRule && Attribute(v, "a") is var a && Attribute(v, "b") is var first && Attribute(v, "c") is var second
            && PowerRule.Supports(a, first, second) && Same(Exponents(first, second))) || facts.Visuals.Any(v => Adds(v, one, other) || Adds(v, other, one) || Subtracts(v, all, one) || Subtracts(v, all, other));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>The two exponents that add to the third: 3, 4, and 7 for a^3 · a^4 = a^7, and for a^7 : a^3 = a^4.</summary>
    private static (int One, int Other, int All) Exponents(int b, int c) => c > 0 ? (b, c, b + c) : (b + c, -c, b);

    /// <summary>The exponents of every pair of powers of one base that an expression writes as one power, also as a^{3 + 4} = a^7.</summary>
    private static IEnumerable<(int One, int Other, int All)?> PowerFacts(string source)
    {
        var text = string.Concat(LessonFacts.Normalize(PowersSideBySide().Replace(Raised(source), "^${n}·"))
            .Replace("\\times", "·", StringComparison.Ordinal).Replace("\\div", "÷", StringComparison.Ordinal).Replace("\\left", string.Empty, StringComparison.Ordinal).Replace("\\right", string.Empty, StringComparison.Ordinal));
        text = BracketsSideBySide().Replace(PowerFraction().Replace(text, "$1÷$2"), "·").Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal);
        var sides = text.Split('=');
        int Exponent(Match match, string name) => int.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture);
        foreach (var side in sides)
        {
            if (PowersSide().Match(side) is not { Success: true } pair)
            {
                continue;
            }

            var (first, second) = (Exponent(pair, "first"), Exponent(pair, "second"));
            var divided = pair.Groups["sign"].Value is "÷" or "/" or "-";
            var x = divided ? first - second : first + second;
            if (sides.Contains($"{pair.Groups["base"].Value}^{x.ToString(CultureInfo.InvariantCulture)}", StringComparer.Ordinal))
            {
                yield return Exponents(first, divided ? -second : second);
            }
        }
    }

    [GeneratedRegex("⁻?[⁰¹²³⁴⁵⁶⁷⁸⁹]+", RegexOptions.CultureInvariant)]
    private static partial Regex RaisedDigits();

    [GeneratedRegex(@"\\frac\{([0-9a-z]+\^[0-9]+)\}\{([0-9a-z]+\^[0-9]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex PowerFraction();

    /// <summary>The end of a power with another right after it, a^3 a^4, which multiplies them. Read before the spaces go: 2^3 2^4 is not 2^32^4.</summary>
    [GeneratedRegex(@"\^(?:\{(?<n>[0-9]+)\}(?:\s|\\[,;:!])*|(?<n>[0-9]+)(?:(?:\s|\\[,;:!])+|(?=[a-z])))(?=(?:[0-9]+|[a-z])\^)", RegexOptions.CultureInvariant)]
    private static partial Regex PowersSideBySide();

    /// <summary>A bracket right after a number, a letter, or another bracket, which also multiplies.</summary>
    [GeneratedRegex(@"\)(?=[0-9a-z(])|(?<=[0-9a-z])\(", RegexOptions.CultureInvariant)]
    private static partial Regex BracketsSideBySide();

    /// <summary>Two powers of the same base with a sign between them, or one with a sign in its exponent.</summary>
    [GeneratedRegex(@"^(?:(?<base>[0-9]{1,4}|[a-z])\^(?<first>[0-9]{1,3})(?<sign>[·÷/])\k<base>\^(?<second>[0-9]{1,3})|(?<base>[0-9]{1,4}|[a-z])\^\{(?<first>[0-9]{1,3})(?<sign>[-+])(?<second>[0-9]{1,3})\})$", RegexOptions.CultureInvariant)]
    private static partial Regex PowersSide();

    /// <summary>
    /// The number of combinations (specs/084 FR-004): with two kinds of things, whatever shows <c>a · b</c>; with three, all three
    /// multiplied at once, or any two multiplied and then the third, written with the result; or a visual of the same three
    /// numbers multiplied, also as a box.
    /// </summary>
    private static DisclosureDecision ForCombinations(LessonFacts facts, int a, int b, int c)
    {
        if (c == Combinations.NoThird)
        {
            return WritesProduct(facts, a, b) ? new DisclosureDecision(true, DisclosureSource.Expression) : ForTimes(facts, a, b);
        }

        var x = Combinations.Ways(a, b, c);
        int[] asked = [.. new[] { a, b, c }.Order()];
        if (WritesCalculation(facts, x, numbers => numbers.Order().SequenceEqual(asked.Select(n => (decimal)n)))
            || asked.Any(third => WritesProduct(facts, x / third, third)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return facts.Visuals.Any(v => ThreeMultiplied(v)?.SequenceEqual(asked) == true) ? new DisclosureDecision(true, DisclosureSource.Visual)
            : asked.Select(third => ForTimes(facts, x / third, third)).FirstOrDefault(d => d.Discloses) ?? DisclosureDecision.No;
    }

    /// <summary>The three numbers a visual multiplies, the smallest first: the sides of a box, also of the one around a pyramid (specs/107), or three kinds of things (specs/084); or null.</summary>
    private static int[]? ThreeMultiplied(LessonVisual v) =>
        Attribute(v, "a") is int a && Attribute(v, "b") is int b && Attribute(v, "c") is int c
        && (v.Type == QuestionForms.CuboidVolume ? Cuboid.Supports(a, b, c) : v.Type == QuestionForms.PyramidVolume ? Pyramid.Supports(a, b, c) : v.Type == QuestionForms.Combinations && c != Combinations.NoThird && Combinations.Supports(a, b, c))
            ? [.. new[] { a, b, c }.Order()]
            : null;

    /// <summary>
    /// The multiplications the working of a number of combinations writes (specs/084), and that of a box: its bottom layer, and
    /// that times the height (PR 167 review).
    /// </summary>
    private static (int Product, int One, int Other)[] ChoiceFacts(LessonVisual v)
    {
        var (a, b, c) = (Attribute(v, "a"), Attribute(v, "b"), Attribute(v, "c"));
        return v.Type == QuestionForms.CuboidVolume ? (Cuboid.Supports(a, b, c) ? [(a * b, a, b), (a * b * c, a * b, c)] : [])
            : v.Type != QuestionForms.Combinations || !Combinations.Supports(a, b, c) ? []
            : c == Combinations.NoThird ? [(a * b, a, b)]
            : [(a * b, a, b), (a * b * c, a * b, c)];
    }

    /// <summary>
    /// The interest on an amount (specs/083 FR-004): the lesson writes a calculation with a year's interest or the amount in it,
    /// as 3 · 80, 180 : 3 · 2, 2000 · 0,04 · 3, or 20 · 4 · 3 by way of 1 percent, equal to the interest, or a year's interest and the time as another
    /// multiplication or division; or has a visual of the same interest for a year and the same time.
    /// </summary>
    private static DisclosureDecision ForInterest(LessonFacts facts, int amount, int rate, int months)
    {
        var (year, x) = (SimpleInterest.Year(amount, rate), SimpleInterest.Kroner(amount, rate, months));
        if (WritesProduct(facts, year, (decimal)months / SimpleInterest.InYear)
            || WritesCalculation(facts, x, numbers => numbers.Contains(year) || numbers.Contains(amount) || (numbers.Length > 2 && numbers.Contains(amount / 100))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        // The last calculation on its own, as 2 · 14, 24 : 4, or 2/3 of 24, also in a visual of whole numbers.
        var ((taken, parts), years) = (SimpleInterest.Part(months), SimpleInterest.IsYears(months));
        if ((years ? ForTimes(facts, taken, year) : ForShare(facts, taken, parts, year)) is { Discloses: true } last)
        {
            return last;
        }

        if (!years && taken == 1 && ForQuotient(facts, year, parts) is { Discloses: true } divided)
        {
            return divided;
        }

        return facts.Visuals.Any(v => InterestOf(v) is var (a, b, c) && (SimpleInterest.Year(a, b), c) == (year, months))
            ? new DisclosureDecision(true, DisclosureSource.Visual)
            : DisclosureDecision.No;
    }

    /// <summary>The amount, the rate, and the months a visual steps through (specs/083), or null when it is of something else.</summary>
    private static (int Amount, int Rate, int Months)? InterestOf(LessonVisual v) =>
        v.Type == QuestionForms.SimpleInterest && Attribute(v, "a") is int a && Attribute(v, "b") is int b && Attribute(v, "c") is int c && SimpleInterest.Supports(a, b, c) ? (a, b, c) : null;

    /// <summary>The multiplications the working of an interest writes, or its divisions read backwards (specs/083).</summary>
    private static (int Product, int One, int Other)[] InterestFacts(LessonVisual v)
    {
        if (InterestOf(v) is not var (amount, rate, months))
        {
            return [];
        }

        var (year, x, (taken, parts)) = (SimpleInterest.Year(amount, rate), SimpleInterest.Kroner(amount, rate, months), SimpleInterest.Part(months));
        return SimpleInterest.IsYears(months) ? [(year, rate, amount / 100), (x, taken, year)]
            : taken == 1 ? [(year, rate, amount / 100), (year, parts, x)]
            : [(year, rate, amount / 100), (year, parts, year / parts), (x, taken, year / parts)];
    }

    /// <summary>
    /// Whether an expression writes a calculation of the numbers wanted, and on another side of an equals sign its value: 24/4
    /// alone shows no answer (PR 166 review).
    /// </summary>
    private static bool WritesCalculation(LessonFacts facts, decimal x, Func<decimal[], bool> wanted) =>
        facts.Expressions.Select(e => Bracketed(e.Source).Split('=').Select(Calculated).ToArray()).Any(sides =>
            sides.Any(side => side is var (value, numbers) && numbers.Length > 1 && Math.Round(value, 6) == x && wanted(numbers))
            && sides.Any(side => side is var (value, numbers) && numbers.Length == 1 && value == x));

    /// <summary>An expression with one sign for each operation, and brackets round every fraction and what is over and under its line.</summary>
    private static string Bracketed(string source)
    {
        var text = LessonFacts.Normalize(Improper(source))
            .Replace("\\times", "·", StringComparison.Ordinal).Replace("\\div", "÷", StringComparison.Ordinal)
            .Replace("\\left(", "(", StringComparison.Ordinal).Replace("\\right)", ")", StringComparison.Ordinal)
            .Replace("\\approx", "=", StringComparison.Ordinal).Replace('≈', '=')
            .Replace("\\%", "%", StringComparison.Ordinal).Replace("{,}", ".", StringComparison.Ordinal).Replace(',', '.');
        for (var before = string.Empty; before != text;)
        {
            before = text;
            text = InnerFraction().Replace(text, "(($1)÷($2))");
        }

        return Adjacent().Replace(SlashFraction().Replace(text, "($1÷$2)"), "·");
    }

    [GeneratedRegex(@"\\frac\{([^{}\\]*)\}\{([^{}\\]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex InnerFraction();

    [GeneratedRegex(@"(?<![0-9./])([0-9]+)/([0-9]+)(?![0-9./])", RegexOptions.CultureInvariant)]
    private static partial Regex SlashFraction();

    /// <summary>
    /// The value of multiplications and divisions, worked from the left with brackets first, and the numbers in them; 4 % is 0.04.
    /// Null for anything else, a division by zero, and a value too large to matter (PR 166 review).
    /// </summary>
    private static (decimal Value, decimal[] Numbers)? Calculated(string side)
    {
        var (at, numbers) = (0, new List<decimal>());
        decimal? Factor()
        {
            if (at < side.Length && side[at] == '(')
            {
                at++;
                var inner = Chain();
                return inner is not null && at < side.Length && side[at++] == ')' ? inner : null;
            }

            var match = PlainNumber().Match(side, at);
            if (!match.Success)
            {
                return null;
            }

            at += match.Length;
            numbers.Add(decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) / (match.Groups[2].Success ? 100 : 1));
            return numbers[^1];
        }

        decimal? Chain()
        {
            var value = Factor();
            while (value is not null && at < side.Length && side[at] is '·' or '÷' or '/')
            {
                var divide = side[at++] != '·';
                value = Factor() is not decimal next || (divide && next == 0) ? null : divide ? value / next : value * next;
            }

            return value;
        }

        try
        {
            return Chain() is decimal value && at == side.Length ? (value, numbers.ToArray()) : null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"\G([0-9]{1,9}(?:\.[0-9]{1,9})?)(%)?", RegexOptions.CultureInvariant)]
    private static partial Regex PlainNumber();

    /// <summary>
    /// The value of a calculation with <see cref="Bracketed"/> signs, and the factors multiplied in it, not those divided by. A sum in
    /// brackets is one factor, worth what it comes to. Null for anything else, and for a sum outside brackets no factors (PR 184 review).
    /// </summary>
    private static (decimal Value, decimal[] Over)? Factored(string side)
    {
        var at = 0;
        bool Next(params char[] signs) => at < side.Length && signs.Contains(side[at]);
        (decimal Value, decimal[] Over, decimal[] Under)? Factor()
        {
            if (Next('('))
            {
                at++;
                var inner = Sum();
                return inner is { } whole && Next(')') && at++ >= 0 ? (whole.Over.Length == 0 ? (whole.Value, [whole.Value], []) : whole) : null;
            }

            var match = PlainNumber().Match(side, at);
            if (!match.Success)
            {
                return null;
            }

            at += match.Length;
            var number = decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) / (match.Groups[2].Success ? 100 : 1);
            return (number, [number], []);
        }

        (decimal Value, decimal[] Over, decimal[] Under)? Chain()
        {
            var value = Factor();
            while (value is { } first && Next('·', '÷', '/'))
            {
                var divide = side[at++] != '·';
                value = Factor() is not { } next || (divide && next.Value == 0) ? null
                    : divide ? (first.Value / next.Value, [.. first.Over, .. next.Under], [.. first.Under, .. next.Over])
                    : (first.Value * next.Value, [.. first.Over, .. next.Over], [.. first.Under, .. next.Under]);
            }

            return value;
        }

        (decimal Value, decimal[] Over, decimal[] Under)? Sum()
        {
            var value = Chain();
            while (value is { } first && Next('+', '-'))
            {
                var sign = side[at++] == '-' ? -1 : 1;
                value = Chain() is { } next ? (first.Value + (sign * next.Value), [], []) : null;
            }

            return value;
        }

        try
        {
            return Sum() is { } all && at == side.Length ? (all.Value, all.Over) : null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    /// <summary>
    /// A drive (specs/080 FR-004): <c>far</c> km at <c>speed</c> km/h takes <c>time</c> hundredths of an hour. The lesson writes the
    /// speed times the time equal to the distance, or the distance divided by one of them equal to the other; or a visual steps
    /// through the same drive, whichever of the three it asks for.
    /// </summary>
    private static DisclosureDecision ForDriving(LessonFacts facts, int far, int speed, int time)
    {
        const int One = DecimalSum.One;
        // Or by way of half hours, as 200 : 5 · 2 = 80 (specs/081), with the division in brackets or as a fraction too (PR 164 review).
        var halves = 2 * time / One;
        string[] halved = time % One == One / 2 ? [$"{far}÷{halves}·2", $"2·{far}÷{halves}", $"{far}·2÷{halves}"] : [];
        if (WritesProduct(facts, speed, time / 100m)
            || facts.Expressions.Select(e => Sides(LessonFacts.Normalize(Improper(e.Source)))).Any(parts => parts.Any(p => halved.Contains(p.Replace('/', '÷'))) && parts.Any(p => IsNumber(p, speed, 1))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        // In whole hours it is a division of whole numbers, which other visuals write too: the equal angles of a polygon (PR 185 review).
        return facts.Visuals.Any(v => Drive(v) == (far, speed, time) || ShowsDivision(v, far * One, speed * One, time)
                || (time % One == 0 && (ProductFacts(v).Any(f => f == (speed, time / One) || f == (time / One, speed)) || Divisions(v).Any(d => d == (far, speed) || d == (far, time / One)))))
            ? new DisclosureDecision(true, DisclosureSource.Visual)
            : DisclosureDecision.No;
    }

    /// <summary>
    /// Whether an expression writes two numbers' product equal to it, or it divided by one of them equal to the other, each number
    /// read by its value, so 2,50 is 2,5. A division is never its own result: 200/80 alone shows no answer. Nor is one in brackets
    /// worked out first, so (180 : 60) = 3 is still a division (PR 163 review).
    /// </summary>
    private static bool WritesProduct(LessonFacts facts, decimal one, decimal other)
    {
        static decimal? Alone(string part) => part.Contains('÷', StringComparison.Ordinal) || part.Contains('/', StringComparison.Ordinal) ? null : FactorValue(part);
        bool Pair(decimal? x, decimal? y) => (x == one && y == other) || (x == other && y == one);
        bool Product(string part) => part.Split('·') is [var x, var y] && Pair(FactorValue(x), FactorValue(y));
        decimal? Divisor(string part) => part.Split('÷', '/') is [var whole, var by] && FactorValue(whole) == one * other ? FactorValue(by) : null;
        return facts.Expressions.SelectMany(e => new[] { PiParts(e), Sides(LessonFacts.Normalize(Improper(e.Source))) }).Any(parts =>
            (parts.Any(Product) && parts.Any(p => Alone(p) == one * other))
            || parts.Any(p => Divisor(p) is decimal by && parts.Any(q => Pair(by, Alone(q)))));
    }

    /// <summary>The distance, the speed, and the time in hundredths of an hour of the drive a visual steps through, or null when it is of something else.</summary>
    private static (int Far, int Speed, int Time)? Drive(LessonVisual v) =>
        !v.Attributes.TryGetValue("a", out var a) || !v.Attributes.TryGetValue("b", out var b) ? null
            : v.Type == QuestionForms.Distance && Distance.Supports(a, b) ? (Distance.Answer(a, b), a, b * DecimalSum.One)
            : v.Type == QuestionForms.TravelTime && TravelTime.Supports(a, b) ? (a, b, TravelTime.Answer(a, b))
            : v.Type == QuestionForms.TravelSpeed && TravelSpeed.Supports(a, b) ? (a, TravelSpeed.Answer(a, b), b * DecimalSum.One / 2)
            : null;

    /// <summary>
    /// The volume of a cylinder (specs/079 FR-004), by its radius <c>r</c> and height <c>h</c>: as the area of a circle, with 3.14
    /// or π times the radius times the radius times the height, also from the area of the bottom, or from the curved side.
    /// </summary>
    private static DisclosureDecision ForCylinder(LessonFacts facts, int r, int h) => ForPiTimes(facts, r * r * h, [r, r * r, h, r * h, 2 * r, 2 * r * h]);

    /// <summary>
    /// Whether a lesson shows 3.14 times the whole number <c>n</c>: it writes a product of that value equal to it, or it divided by
    /// one factor equal to another, where a factor is 3.14, alone or times one of <c>parts</c>; or a visual works it out.
    /// </summary>
    private static DisclosureDecision ForPiTimes(LessonFacts facts, int n, int[] parts)
    {
        const decimal Pi = 3.14m;
        var value = Pi * n;
        static decimal?[] Factors(string part) => part.Split('·').Select(FactorValue).ToArray();
        static decimal? Product(decimal?[] factors) => factors.Aggregate((decimal?)1, (all, f) => all * f is decimal product && product < 1_000_000 ? product : null);
        bool OfCircle(decimal? f) => f == Pi || parts.Any(p => f == Pi * p);
        bool Result(string part) => IsNumber(part, (long)CircleCircumference.Pi * n, DecimalSum.One);
        bool Asked(string part) => Factors(part) is { Length: > 1 } factors && Product(factors) == value && factors.Any(OfCircle);
        bool Checked(string[] sides) => sides.Any(side => side.Split(side.Contains('÷', StringComparison.Ordinal) ? '÷' : '/') is [var whole, var by] && Result(whole)
            && Product(Factors(by)) is decimal one && sides.Any(other => other != side && Product(Factors(other)) is decimal two && one * two == value && (OfCircle(one) || OfCircle(two))));
        return facts.Expressions.Select(PiParts).Any(sides => (sides.Any(Asked) && sides.Any(Result)) || Checked(sides)) ? new DisclosureDecision(true, DisclosureSource.Expression)
            : facts.Visuals.Any(v => PiTimes(v).Contains(n)) ? new DisclosureDecision(true, DisclosureSource.Visual)
            : DisclosureDecision.No;
    }

    /// <summary>
    /// The whole numbers a visual multiplies by 3.14 on its way or at its end: a diameter (specs/076, specs/078); the radius, for
    /// half the circumference, and the radius times itself (specs/077); or that, and that times the height (specs/079).
    /// </summary>
    private static int[] PiTimes(LessonVisual v) =>
        CircleDiameter(v) is int d ? [d]
            : CylinderOf(v) is var (radius, height) ? [radius * radius, radius * radius * height]
            : CircleRadius(v) is int r ? [r, r * r]
            : [];

    /// <summary>The radius and the height of the cylinder a visual steps through (specs/079), or null when it is of something else.</summary>
    private static (int Radius, int Height)? CylinderOf(LessonVisual v) =>
        v.Type == QuestionForms.CylinderVolume && v.Attributes.TryGetValue("a", out var a) && v.Attributes.TryGetValue("b", out var b) && v.Attributes.TryGetValue("c", out var c) && Cylinder.Supports(a, b, c)
            ? (Cylinder.Radius(a, c), b)
            : null;

    /// <summary>The radius of the circle whose area a visual steps through (specs/077), or null when it is of something else.</summary>
    private static int? CircleRadius(LessonVisual v) =>
        v.Type == QuestionForms.CircleArea && v.Attributes.TryGetValue("a", out var a) && v.Attributes.TryGetValue("b", out var b) && CircleArea.Supports(a, b)
            ? CircleArea.Radius(a, b)
            : null;

    /// <summary>
    /// The circumference of a circle (specs/076 FR-004), by its diameter <c>d</c>: the lesson writes 3.14 or π times the diameter,
    /// or times numbers that multiply to it, as <c>2 · 3,14 · 3</c>, equal to the circumference, or the circumference divided by one
    /// of the two equal to the other; or has a visual of a circle with that diameter, or of 3.14 times it.
    /// </summary>
    private static DisclosureDecision ForCircumference(LessonFacts facts, int d)
    {
        // By value, so 8.0 is 8, and 2 · 3.14 written as 6.28 leads to the radius (PR 161 review).
        const int One = DecimalSum.One;
        const int Pi = CircleCircumference.Pi;
        const decimal Around = Pi / 100m;
        static decimal? Product(IEnumerable<decimal?> factors) => factors.Aggregate((decimal?)1, (all, f) => all * f is decimal product && product < 1_000_000 ? product : null);
        static decimal?[] Factors(string part) => part.Split('·').Select(FactorValue).ToArray();
        bool Result(string part) => IsNumber(part, (long)Pi * d, One);
        bool Asked(string part) => Factors(part) is { Length: > 1 } factors && factors.Any(f => f is Around or 2 * Around) && Product(factors) == Around * d;
        bool Pair(decimal? one, decimal? two) => one * two == Around * d && (one is Around or 2 * Around || two is Around or 2 * Around);
        // The circumference divided once, or by 3.14 and then by 2.
        bool Checked(string[] parts) => parts.Any(part => part.Split('÷', '/') is [var whole, .. { Length: > 0 } by] && Result(whole)
            && Product(by.SelectMany(Factors)) is decimal one && parts.Any(other => other != part && Pair(one, Product(Factors(other)))));
        if (facts.Expressions.Select(PiParts).Any(parts => (parts.Any(Asked) && parts.Any(Result)) || Checked(parts)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => PiTimes(v).Contains(d)
            || ShowsDivision(v, Pi * d, d * One, Pi)
            || (v.Type is QuestionForms.DecimalShift or QuestionForms.DecimalProduct && Attribute(v, "a") == Pi && Attribute(v, "b") == d * One));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// The diameter of the circle a visual steps through, to its circumference (specs/076) or from it (specs/078), or null when it
    /// is of something else.
    /// </summary>
    private static int? CircleDiameter(LessonVisual v) =>
        !v.Attributes.TryGetValue("a", out var a) || !v.Attributes.TryGetValue("b", out var b) ? null
            : v.Type == QuestionForms.CircleCircumference && CircleCircumference.Supports(a, b) ? CircleCircumference.Across(a, b)
            : v.Type == QuestionForms.CircleDiameter && CircleMeasure.Supports(a, b) ? CircleMeasure.Across(a)
            : null;

    /// <summary>
    /// The multiplications of whole numbers a visual of a circle works out on its way (specs/076): three diameters, 3 · 5 = 15,
    /// and, from a radius, the diameter, 2 · 3 = 6; and of an area, the radius from a diameter, 8 : 2 = 4 (specs/077), as for a cylinder (specs/079).
    /// </summary>
    private static (int Product, int One, int Other)[] CircleFacts(LessonVisual v) =>
        CircleRadius(v) is int r && Attribute(v, "b") == CircleCircumference.Diameter ? [(2 * r, 2, r)]
            : CylinderOf(v) is var (radius, _) ? (Attribute(v, "c") == CircleCircumference.Diameter ? [(2 * radius, 2, radius)] : [])
            : CircleDiameter(v) is not int d ? []
            : v.Type == QuestionForms.CircleDiameter ? (Attribute(v, "b") == CircleCircumference.Radius ? [(d, 2, d / 2)] : [])
            : Attribute(v, "b") == CircleCircumference.Radius ? [(3 * d, 3, d), (d, 2, d / 2)]
            : [(3 * d, 3, d)];

    /// <summary>
    /// The area of a trapezoid (specs/050 FR-005): a visual of a trapezoid with the same sides and height, which ends on
    /// the same calculation; or the calculation written with its result, as <c>(6 + 2) · 4 : 2 = 16</c>, the parallel
    /// sides' mean times the height, as <c>(6 + 2) : 2 · 4 = 16</c>, or the parallelogram halved, as <c>32 : 2 = 16</c>.
    /// </summary>
    private static DisclosureDecision ForTrapezoid(LessonFacts facts, int a, int b, int c)
    {
        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.TrapezoidArea
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
            && va == a && vb == b && vc == c);
        if (shown)
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        var whole = TrapezoidArea.Whole(a, b, c);
        var calculations = new List<string> { Text($"{whole}÷2"), Text($"{whole}/2") };
        foreach (var sum in new[] { $"({a}+{b})", $"({b}+{a})" })
        {
            calculations.AddRange([
                Text($"{sum}·{c}÷2"), Text($"{c}·{sum}÷2"), Text($"{sum}·{c}/2"), Text($"{c}·{sum}/2"),
                Text($"\\frac{{{sum}·{c}}}{{2}}"), Text($"\\frac{{{c}·{sum}}}{{2}}"), Text($"{{{sum}·{c}}}/2"), Text($"{{{c}·{sum}}}/2"),
                Text($"{sum}÷2·{c}"), Text($"{c}·{sum}÷2"), Text($"\\frac{{{sum[1..^1]}}}{{2}}·{c}"), Text($"{{{sum[1..^1]}}}/2·{c}"), Text($"{c}·\\frac{{{sum[1..^1]}}}{{2}}"), Text($"{c}·{{{sum[1..^1]}}}/2"),
            ]);
        }

        return Written(facts, [.. calculations], TrapezoidArea.Answer(a, b, c))
            ? new DisclosureDecision(true, DisclosureSource.Expression)
            : DisclosureDecision.No;
    }

    /// <summary>
    /// Putting a number in an expression (specs/051 FR-005): a visual of the same expression and value; or the
    /// calculation written with its result, with the value in place of <c>x</c>, as <c>3 · 4 + 2 = 14</c>, in either
    /// order; the product added to the constant, as <c>12 + 2 = 14</c>; or the expression itself, as <c>3x + 2 = 14</c> or
    /// <c>3 · x + 2 = 14</c>.
    /// </summary>
    private static DisclosureDecision ForSubstitution(LessonFacts facts, int a, int b, int c)
    {
        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.Substitution
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
            && va == a && vb == b && vc == c);
        if (shown)
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        var p = Substitution.Product(a, c);
        var calculations = new List<string> { Text($"{p}+{b}"), Text($"{b}+{p}"), Text($"{a}x+{b}"), Text($"{b}+{a}x"), Text($"{a}·x+{b}"), Text($"{b}+{a}·x"), Text($"x·{a}+{b}"), Text($"{b}+x·{a}") };
        foreach (var product in new[] { $"{a}·{c}", $"{c}·{a}", $"{a}\\times{c}", $"{c}\\times{a}", $"{a}·({c})", $"{a}({c})" })
        {
            calculations.AddRange([Text($"{product}+{b}"), Text($"{b}+{product}")]);
        }

        return Written(facts, [.. calculations], Substitution.Answer(a, b, c))
            ? new DisclosureDecision(true, DisclosureSource.Expression)
            : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a/b = ?/c</c> (specs/016 FR-007): one equality that writes both fractions, in either order and perhaps with
    /// steps between; a visual that steps from one to the other; or an explorer that passes both.
    /// </summary>
    private static DisclosureDecision ForEqualFraction(LessonFacts facts, int a, int b, int c)
    {
        static string Written(long top, long bottom) => string.Create(CultureInfo.InvariantCulture, $"{top}/{bottom}");

        var (given, sought) = (Written(a, b), Written((long)a * c / b, c));
        bool Both(IReadOnlyCollection<string> shown) => shown.Contains(given, StringComparer.Ordinal) && shown.Contains(sought, StringComparer.Ordinal);

        if (facts.Expressions.Any(e => Both(e.Normalized.Split('='))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var visible = facts.Visuals.Any(v => v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && vb > 0 && v.Type switch
        {
            "equal-fraction" => v.Attributes.TryGetValue("c", out var vc) && Both([Written(va, vb), Written((long)va * vc / vb, vc)]),
            QuestionForms.SimplifyFraction => SimplifyFraction.Supports(va, vb) && Both([Written(va, vb), Written(SimplifyFraction.Answer(va, vb).Numerator, SimplifyFraction.Answer(va, vb).Denominator)]), // specs/072
            QuestionForms.WholeByFraction => v.Attributes.TryGetValue("c", out var vc) && WholeByFraction.Supports(va, vb, vc) && Both([Written(WholeByFraction.Answer(va, vb, vc).Numerator, WholeByFraction.Answer(va, vb, vc).Denominator), Written(WholeByFraction.Lowest(va, vb, vc).Numerator, WholeByFraction.Lowest(va, vb, vc).Denominator)]), // specs/075
            QuestionForms.FractionShare => v.Attributes.TryGetValue("c", out var vc) && FractionShare.Supports(va, vb, vc) && Both([Written(FractionShare.Answer(va, vb, vc).Numerator, FractionShare.Answer(va, vb, vc).Denominator), Written(FractionShare.Lowest(va, vb, vc).Numerator, FractionShare.Lowest(va, vb, vc).Denominator)]), // specs/074
            QuestionForms.FractionTimes => v.Attributes.TryGetValue("c", out var vc) && FractionTimes.Supports(va, vb, vc) && Both([Written(va * vb, vc), Written(FractionTimes.Lowest(va, vb, vc).Numerator, FractionTimes.Lowest(va, vb, vc).Denominator)]), // specs/073
            "equal-fractions-explorer" => EqualFractionsExplorer.Supports(va, vb) && Both(EqualFractionsExplorer.States(va, vb).Select(s => Written(s.Numerator, s.Denominator)).ToList()),
            _ => false,
        });
        return visible ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a/c + b/c</c> or <c>a/c − b/c</c> (specs/016 FR-007): the calculation as written and a fraction equal to its
    /// result in the same equality, before or after it, perhaps with steps between, as in <c>1/4 + 1/4 = 2/4 = 1/2</c>; or a visual for the same numbers. A sum
    /// counts in either order.
    /// </summary>
    private static DisclosureDecision ForFractions(LessonFacts facts, int a, int b, int c, bool difference)
    {
        static string Written(int first, char operation, int second, int parts) =>
            string.Create(CultureInfo.InvariantCulture, $"{first}/{parts}{operation}{second}/{parts}");

        var answer = difference ? (long)a - b : (long)a + b;
        string[] calculations = difference ? [Written(a, '-', b, c)] : [Written(a, '+', b, c), Written(b, '+', a, c)];
        bool Result(string part) => IsNumber(part, answer, c);

        foreach (var expression in facts.Expressions)
        {
            var written = expression.Normalized.Split('=');
            var start = Array.FindIndex(written, p => calculations.Contains(p, StringComparer.Ordinal));
            if (start >= 0 && written.Where((_, index) => index != start).Any(Result))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        var shown = facts.Visuals.Any(v => v.Type == (difference ? "fraction-difference" : "fraction-sum")
            && v.Attributes.TryGetValue("c", out var vc) && vc == c
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && ((va, vb) == (a, b) || (!difference && (va, vb) == (b, a))))
            || (!difference && a == b && facts.Visuals.Any(v => ShowsTimes(v, 2, b, c))); // 2 · 2/5 is 2/5 + 2/5 (specs/073)
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a/b · c/d</c> (specs/059 FR-005): the calculation in either order, as <c>2/3 · 4/5</c>, or with the numbers already
    /// brought together, as <c>\frac{2 · 4}{3 · 5}</c>, and any fraction equal to its result in the same equality; or a visual
    /// for the same two fractions in either order.
    /// </summary>
    private static DisclosureDecision ForFractionProduct(LessonFacts facts, int a, int b, int c, int d)
    {
        static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        var (top, bottom) = FractionProduct.Answer(a, b, c, d);
        string[] tops = [Text($"{a}·{c}"), Text($"{c}·{a}")];
        string[] bottoms = [Text($"{b}·{d}"), Text($"{d}·{b}")];
        string[] calculations =
        [
            Text($"{a}/{b}·{c}/{d}"), Text($"{c}/{d}·{a}/{b}"),
            .. tops.SelectMany(over => bottoms.SelectMany(under => new[] { $"\\frac{{{over}}}{{{under}}}", $"({over})/({under})", $"({over})÷({under})" })),
        ];
        bool Result(string part) => IsNumber(part, top, bottom);
        if (facts.Expressions.Select(e => PlainFractions(e).Split('=')).Any(parts => parts.Any(calculations.Contains) && parts.Any(Result)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.FractionProduct
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && v.Attributes.TryGetValue("c", out var vc) && v.Attributes.TryGetValue("d", out var vd)
            && ((va, vb, vc, vd) == (a, b, c, d) || (va, vb, vc, vd) == (c, d, a, b))
            || ShowsShare(v, (va, vb, vc) => (c == 1 && (va, vb, vc) == (a, b, d)) || (a == 1 && (va, vb, vc) == (c, d, b)))); // half of 3/4 is 3/4 : 2 (specs/074)
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a/b ± c/d</c> with different denominators (specs/022 FR-005): the calculation as written, a sum in either order,
    /// and any fraction equal to its result in the same equality, before or after it, perhaps with steps between, as in
    /// <c>1/2 + 1/3 = 3/6 + 2/6 = 5/6</c> or <c>5/6 = 1/2 + 1/3</c>; or a visual for the same calculation, a sum in either order.
    /// </summary>
    private static DisclosureDecision ForUnlikeFractions(LessonFacts facts, int a, int b, int c, int d, bool difference)
    {
        static string Written(int p, int q, char operation, int r, int s) =>
            string.Create(CultureInfo.InvariantCulture, $"{p}/{q}{operation}{r}/{s}");

        var (parts, first, second) = UnlikeFractions.Rewritten(a, b, c, d);
        var answer = difference ? (long)first - second : (long)first + second;
        string[] calculations = difference ? [Written(a, b, '-', c, d)] : [Written(a, b, '+', c, d), Written(c, d, '+', a, b)];
        bool Result(string part) => IsNumber(part, answer, parts);

        foreach (var expression in facts.Expressions)
        {
            var written = expression.Normalized.Split('=');
            var start = Array.FindIndex(written, p => calculations.Contains(p, StringComparer.Ordinal));
            if (start >= 0 && written.Where((_, index) => index != start).Any(Result))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        var shown = facts.Visuals.Any(v => v.Type == (difference ? "unlike-fraction-difference" : "unlike-fraction-sum")
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && v.Attributes.TryGetValue("c", out var vc) && v.Attributes.TryGetValue("d", out var vd)
            && ((va, vb, vc, vd) == (a, b, c, d) || (!difference && (va, vb, vc, vd) == (c, d, a, b))));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a + b</c> or <c>a − b</c> with numbers that may be negative (specs/015 FR-004): the calculation as written and
    /// then its result, perhaps with steps between, as in <c>5 + (−3) = 5 − 3 = 2</c>, which shows the answer to both
    /// calculations; a number-line visual for the same numbers; like terms whose numbers are added or subtracted so (specs/087); or an explorer that starts at <c>a</c>, which writes every
    /// <c>a + n</c> and <c>a − n</c> with a positive n. A sum counts in either order, except on an explorer, which walks
    /// from its start only.
    /// </summary>
    private static DisclosureDecision ForIntegers(LessonFacts facts, int a, int b, bool difference)
    {
        static string Written(int first, char operation, int second) =>
            LessonFacts.Normalize($"{Instance.Signed(first)}{operation}{Instance.Bracketed(second)}");

        var answer = difference ? a - b : a + b;
        string[] calculations = difference ? [Written(a, '-', b)] : [Written(a, '+', b), Written(b, '+', a)];
        var result = LessonFacts.Normalize(Instance.Signed(answer));
        foreach (var expression in facts.Expressions)
        {
            var parts = expression.Normalized.Split('=');
            var start = Array.FindIndex(parts, p => calculations.Contains(p, StringComparer.Ordinal));
            if (start >= 0 && parts.Skip(start + 1).Contains(result, StringComparer.Ordinal))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        foreach (var visual in facts.Visuals)
        {
            if (difference ? Subtracts(visual, a, b) : Adds(visual, a, b))
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }
        }

        return DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a + ? = b</c> (specs/014 FR-003): a ten-frame explorer lets the learner choose any number and shows its
    /// partner, so it shows every missing part of ten; and a lesson shows the missing part when it shows the sum
    /// <c>a + (b − a)</c> as <c>b</c>, in either order, as an expression or a worked visual. A make-ten visual for
    /// <c>m + n</c> also names on its way what m needs to make ten (<c>explain.makeTen.need</c>), whatever n is, so it
    /// shows the bond of m and 10 − m in either order (PR 69 review).
    /// </summary>
    private static DisclosureDecision ForMissingPart(LessonFacts facts, int a, int b)
    {
        if (b == 10 && facts.Visuals.Any(v => v.Type == "ten-frame-explorer"
            || (v.Type == "make-ten" && v.Attributes.TryGetValue("a", out var va) && va >= 0 && va <= 10 && (va == a || 10 - va == a))))
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        return ForSum(facts, a, b - a);
    }

    /// <summary>The sum <c>a + b</c>: an expression that starts with it in either order and ends with the sum, or a worked visual with both, like terms among them.</summary>
    private static DisclosureDecision ForSum(LessonFacts facts, int a, int b)
    {
        var sum = (a + b).ToString(CultureInfo.InvariantCulture);
        string[] starts =
        [
            string.Create(CultureInfo.InvariantCulture, $"{a}+{b}"),
            string.Create(CultureInfo.InvariantCulture, $"{b}+{a}"),
        ];

        foreach (var expression in facts.Expressions)
        {
            var parts = expression.Normalized.Split('=');
            if (parts.Length > 1 && starts.Contains(parts[0], StringComparer.Ordinal) && parts[^1] == sum)
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        foreach (var visual in facts.Visuals)
        {
            if (Adds(visual, a, b) || (WorkedVisuals.Contains(visual.Type)
                && visual.Attributes.TryGetValue("a", out var va)
                && visual.Attributes.TryGetValue("b", out var vb)
                && ((va == a && vb == b) || (va == b && vb == a))))
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }
        }

        return DisclosureDecision.No;
    }

    /// <summary>
    /// <c>x + a = b</c> (specs/009 FR-006): a balance explorer steps to the solution of every equation it shows level on
    /// the way, so one for <c>x + 3 = 7</c> also solves <c>x + 2 = 6</c> and <c>x + 1 = 5</c> (PR 65 review); and a
    /// lesson shows it when <c>x = b − a</c> follows this equation before another equation <c>x + c = d</c> begins, in
    /// document order. A solution belongs to the equation it follows, so <c>x = 4</c> in the worked example for
    /// <c>x + 3 = 7</c> does not disclose <c>x + 6 = 10</c> from a later list (PR 63 review).
    /// </summary>
    private static DisclosureDecision ForEquation(LessonFacts facts, int a, int b)
    {
        (int A, int B)? solving = null;
        foreach (var expression in facts.Expressions)
        {
            var normalized = expression.Normalized;
            var equation = EquationPattern().Match(normalized);
            if (equation.Success)
            {
                solving = (Number(equation.Groups[1].Value), Number(equation.Groups[2].Value));
                continue;
            }

            if (ProductPattern().IsMatch(normalized) || TwoStepPattern().IsMatch(normalized) || BothSidesPattern().IsMatch(normalized))
            {
                solving = null; // an equation ax = b, ax + c = b, or ax + c = dx + b begins: a solution after it is not this one's (specs/010 to 012)
                continue;
            }

            var solution = SolutionPattern().Match(normalized);
            if (solution.Success && solving == (a, b) && Number(solution.Groups[1].Value) == b - a)
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        foreach (var visual in facts.Visuals)
        {
            if (visual.Type == "balance-explorer"
                && visual.Attributes.TryGetValue("a", out var va) && a >= 1 && a <= va
                && visual.Attributes.TryGetValue("b", out var vb) && (long)vb - va == (long)b - a)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }
        }

        return DisclosureDecision.No;
    }

    /// <summary>
    /// <c>ax = b</c> (specs/010): a sharing explorer with the same a and b steps to the solution, and so does a two-step
    /// explorer or a both-sides explorer whose boxes stand alone as <c>ax = b</c> on the way (specs/011, PR 65 review,
    /// specs/012); and a lesson shows it when <c>x = b / a</c> follows <c>ax = b</c> before another equation begins, as
    /// for <c>x + a = b</c>.
    /// </summary>
    private static DisclosureDecision ForProduct(LessonFacts facts, int a, int b)
    {
        (int A, int B)? solving = null;
        foreach (var expression in facts.Expressions)
        {
            var normalized = expression.Normalized;
            var product = ProductPattern().Match(normalized);
            if (product.Success || EquationPattern().IsMatch(normalized) || TwoStepPattern().IsMatch(normalized) || BothSidesPattern().IsMatch(normalized))
            {
                solving = product.Success ? (Number(product.Groups[1].Value), Number(product.Groups[2].Value)) : null;
                continue;
            }

            var solution = SolutionPattern().Match(normalized);
            if (solution.Success && solving == (a, b) && (long)Number(solution.Groups[1].Value) * a == b)
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        foreach (var visual in facts.Visuals)
        {
            if (visual.Type == "balance-sharing-explorer"
                && visual.Attributes.TryGetValue("a", out var va) && va == a
                && visual.Attributes.TryGetValue("b", out var vb) && vb == b)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            if (visual.Type == "balance-two-step-explorer"
                && visual.Attributes.TryGetValue("a", out var ta) && ta == a
                && visual.Attributes.TryGetValue("c", out var tc)
                && visual.Attributes.TryGetValue("b", out var tb) && (long)tb - tc == b)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            if ((BothSidesVisual(visual) is var (ba, bc, bd, bb) && (long)ba - bd == a && (long)bb - bc == b)
                || (PairSolved(visual) is var (count, total, _) && (count, total) == (a, b)) // two equations without y (specs/092)
                || (visual.Type == QuestionForms.LineZero && LineZero.Supports(Attribute(visual, "a"), Attribute(visual, "b")) && (Attribute(visual, "a"), -Attribute(visual, "b")) == (a, b))) // 4x = 12 for y = 4x - 12 (specs/104)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }
        }

        return DisclosureDecision.No;
    }

    /// <summary>
    /// Common factors and multiples (specs/025 FR-005): a lesson shows the answer when it has a visual of the same
    /// question, which steps to its answer; or when it writes both lists that hold it, as in <c>4, 8, 12, 16</c> and
    /// <c>6, 12, 18</c>: every factor of each number, or the multiples of each number from the number itself on, far
    /// enough to reach the least common multiple. <c>6, 12, 18</c> is no list of the multiples of 3.
    /// What a lesson says in words is not seen here, so its examples state answers only for its own visuals' numbers.
    /// </summary>
    private static DisclosureDecision ForCommon(LessonFacts facts, string form, int a, int b)
    {
        // Simplifying a fraction names the greatest common factor of its two numbers (specs/072).
        var shown = facts.Visuals.Any(v => v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && ((v.Type == form && (va, vb) == (a, b))
                || (form == QuestionForms.CommonFactor && v.Type == QuestionForms.SimplifyFraction && ((va, vb) == (a, b) || (va, vb) == (b, a)))
                || (form == QuestionForms.CommonFactor && v.Type == QuestionForms.FactorOut && FactorOut.Supports(va, vb) && ((va, Math.Abs(vb)) == (a, b) || (Math.Abs(vb), va) == (a, b))))); // specs/089
        if (shown)
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        // A list separates its numbers with a comma and a space, as the notation reads it: 2,4 is a decimal, 2, 4 a list.
        // One number is a list too: 4 is every multiple of 4 up to the least common multiple of 2 and 4 (PR 106 review).
        var lists = facts.Expressions
            .Select(e => ListSeparator().Split(e.Source.Trim()))
            .Select(members => members.Select(m => int.TryParse(LessonFacts.Normalize(m), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : (int?)null).ToArray())
            .Where(members => members.All(n => n is not null))
            .Select(members => members.Select(n => n!.Value).ToArray())
            .ToList();
        var x = CommonFactors.Answer(form, a, b);
        bool Listed(int n) => form == QuestionForms.CommonFactor
            ? lists.Any(l => l.Order().SequenceEqual(CommonFactors.Factors(n)))
            : lists.Any(l => l.Contains(x) && l.SequenceEqual(CommonFactors.Multiples(n, l.Length)));
        return Listed(a) && Listed(b) ? new DisclosureDecision(true, DisclosureSource.Expression) : DisclosureDecision.No;
    }

    /// <summary>
    /// The order of operations (specs/024 FR-005): a lesson shows the answer when one line writes the question and, after
    /// it, its value, as in <c>3 + 4 · 2 = 3 + 8 = 11</c> or <c>11 = 3 + 4 · 2</c>; or when it has a visual of the same
    /// question, which steps to its value.
    /// </summary>
    private static DisclosureDecision ForOrder(LessonFacts facts, string form, int a, int b, int c)
    {
        var question = LessonFacts.Normalize(form switch
        {
            QuestionForms.PlusTimes => $"{a}+{b}·{c}",
            QuestionForms.MinusTimes => $"{a}-{b}·{c}",
            _ => $"({a}+{b})·{c}",
        });
        var answer = OrderOfOperations.Answer(form, a, b, c).ToString(CultureInfo.InvariantCulture);
        foreach (var expression in facts.Expressions)
        {
            var members = expression.Normalized.Split('=');
            if (members.Contains(question, StringComparer.Ordinal) && members.Contains(answer, StringComparer.Ordinal))
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        var shown = facts.Visuals.Any(v => v.Type == form
            && v.Attributes.TryGetValue("a", out var va) && va == a
            && v.Attributes.TryGetValue("b", out var vb) && vb == b
            && v.Attributes.TryGetValue("c", out var vc) && vc == c);
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>ax + c = b</c> with negative numbers (specs/023 FR-005): a lesson shows it when <c>x</c> and its value follow the
    /// equation before another equation begins, as in <c>x = 3 − 7 = −4</c>, perhaps with <c>ax = b − c</c> of the same working between, which
    /// that solution answers too; or when it has a visual for the same equation, or for one whose working passes through it. <c>x − 4</c>, <c>x + (−4)</c>, <c>x</c> for <c>1x</c>, and <c>−x</c> for <c>−1x</c> all count.
    /// </summary>
    private static DisclosureDecision ForSignedEquation(LessonFacts facts, int a, int c, int b)
    {
        var solving = new List<(long A, long C, long B)>();
        foreach (var expression in facts.Expressions)
        {
            var normalized = expression.Normalized;
            var written = normalized.Split('=');

            // A line set to zero in one go, y = 2x - 6 = 0, is that equation (PR 187 review).
            var members = written.Length == 3 && written.Count(member => member == "y") == 1 ? [.. written.Where(member => member != "y")] : written;
            normalized = string.Join('=', members);

            // The same equation the other way round: 0 = 2x - 6 (specs/104).
            if (members is [var number, var side] && side.Contains('x', StringComparison.Ordinal) && SignedNumberPattern().IsMatch(number))
            {
                members = [side, number];
                normalized = $"{side}={number}";
            }

            // x and its value, perhaps worked out on the way: x = 3 − 7 = −4.
            if (members.Length >= 2 && members[0] == "x" && SignedNumberPattern().Match(members[^1]) is { Success: true } solution)
            {
                if (solving.Contains((a, c, b)) && long.TryParse(solution.Groups[1].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) && (value * a) + c == b)
                {
                    return new DisclosureDecision(true, DisclosureSource.Expression);
                }

                solving.Clear();
                continue;
            }

            var equation = SignedEquationPattern().Match(normalized);
            if (!equation.Success)
            {
                // An equation with x on both sides, such as 3x + 9 = x + 3, begins working of its own (PR 104 review); a line
                // that does the same to both sides, such as x + 7 − 7 = 3 − 7, continues this one.
                if (written.Skip(1).Any(member => member.Contains('x', StringComparison.Ordinal)))
                {
                    solving.Clear();
                }

                continue;
            }

            var factor = equation.Groups[1].Value switch { "" => 1L, "-" => -1L, var digits => long.Parse(digits, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) };
            var addend = equation.Groups[2].Success ? long.Parse(equation.Groups[3].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) * (equation.Groups[2].Value == "-" ? -1 : 1) : 0;
            var right = long.Parse(equation.Groups[4].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            var halfway = solving.Count == 1 && solving[0] is var (sa, sc, sb) && factor == sa && addend == 0 && right == sb - sc;
            if (!halfway)
            {
                solving.Clear();
            }

            solving.Add((factor, addend, right));
        }

        // A visual steps through its equation and, when it has both an addend and a factor other than 1, through the line
        // ax = b − c on the way, which it solves too (PR 104 review).
        var shown = facts.Visuals.Any(v => v.Type == "signed-equation"
            && v.Attributes.TryGetValue("a", out var va) && va == a
            && v.Attributes.TryGetValue("c", out var vc) && v.Attributes.TryGetValue("b", out var vb)
            && ((vc == c && vb == b) || (c == 0 && va != 1 && vc != 0 && vb - vc == b)))
            // A line with 0 put in for y: ax + b = 0, and then ax = -b (specs/104).
            || facts.Visuals.Any(v => v.Type == QuestionForms.LineZero && LineZero.Supports(Attribute(v, "a"), Attribute(v, "b")) && Attribute(v, "a") == a
                && ((c, b) == (Attribute(v, "b"), 0) || (c, b) == (0, -Attribute(v, "b"))));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>ax + c = b</c> (specs/011): a two-step explorer steps to the solution of every equation it shows on the way, so
    /// one for <c>2x + 3 = 11</c> also solves <c>2x + 2 = 10</c> and <c>2x + 1 = 9</c> (PR 65 review); and a lesson
    /// shows it when <c>x = (b − c) / a</c> follows <c>ax + c = b</c> before another equation begins. The intermediate
    /// <c>ax = b − c</c> of the same working continues it rather than beginning another equation. A both-sides explorer
    /// shows such an equation too once its boxes are off the right (specs/012).
    /// </summary>
    private static DisclosureDecision ForTwoStep(LessonFacts facts, int a, int c, int b)
    {
        (int A, int C, int B)? solving = null;
        foreach (var expression in facts.Expressions)
        {
            var normalized = expression.Normalized;
            var twoStep = TwoStepPattern().Match(normalized);
            if (twoStep.Success)
            {
                solving = (Number(twoStep.Groups[1].Value), Number(twoStep.Groups[2].Value), Number(twoStep.Groups[3].Value));
                continue;
            }

            var product = ProductPattern().Match(normalized);
            if (product.Success)
            {
                var halfway = solving is var (sa, sc, sb) && Number(product.Groups[1].Value) == sa && (long)Number(product.Groups[2].Value) == (long)sb - sc;
                if (!halfway)
                {
                    solving = null;
                }

                continue;
            }

            if (EquationPattern().IsMatch(normalized) || BothSidesPattern().IsMatch(normalized))
            {
                solving = null;
                continue;
            }

            var solution = SolutionPattern().Match(normalized);
            if (solution.Success && solving == (a, c, b) && ((long)Number(solution.Groups[1].Value) * a) + c == b)
            {
                return new DisclosureDecision(true, DisclosureSource.Expression);
            }
        }

        foreach (var visual in facts.Visuals)
        {
            if (visual.Type == "balance-two-step-explorer"
                && visual.Attributes.TryGetValue("a", out var va) && va == a
                && visual.Attributes.TryGetValue("c", out var vc) && c >= 1 && c <= vc
                && visual.Attributes.TryGetValue("b", out var vb) && (long)vb - vc == (long)b - c)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }

            if (BothSidesVisual(visual) is var (ba, bc, bd, bb) && (long)ba - bd == a && c >= 1 && c <= bc && (long)bb - bc == (long)b - c)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }
        }

        return DisclosureDecision.No;
    }

    /// <summary>
    /// <c>ax + c = dx + b</c> (specs/012): a both-sides explorer steps to the solution of every equation it shows on the
    /// way, taking boxes and weights off in either order, so one for <c>3x + 2 = x + 8</c> also solves
    /// <c>3x + 1 = x + 7</c>; and a lesson shows it when <c>x = (b − c) / (a − d)</c> follows <c>ax + c = dx + b</c>
    /// before another equation begins. The intermediate <c>(a − d)x + c = b</c> and <c>(a − d)x = b − c</c> of the same
    /// working continue it rather than beginning another equation, and so does a both-sides equation with fewer boxes or
    /// weights on both pans than the equation before it, which the solution also answers (PR 66 review):
    /// <c>5x + 2 = 2x + 14</c>, then <c>4x + 2 = x + 14</c>, <c>3x + 2 = 14</c>, <c>3x = 12</c>, and <c>x = 4</c> shows
    /// the answer to both. A solution ends the working.
    /// </summary>
    private static DisclosureDecision ForBothSides(LessonFacts facts, int a, int c, int d, int b)
    {
        // The equation the working began with, the both-sides equations it has passed through since, and the boxes on
        // the right and loose weights on the left of its latest equation: each step may only take more of them off both
        // pans than the step before, so a new example that adds a box or a weight begins another working (PR 66 review).
        (int A, int C, int D, int B)? solving = null;
        var passed = new List<(int A, int C, int D, int B)>();
        (int D, int C) latest = (0, 0);
        void Begin((int A, int C, int D, int B)? equation)
        {
            solving = equation;
            passed.Clear();
            if (equation is { } begun)
            {
                passed.Add(begun);
                latest = (begun.D, begun.C);
            }
        }

        bool Continues(long boxes, long rest, int rightBoxes, int weights) =>
            solving is var (sa, sc, sd, sb) && boxes == (long)sa - sd && rest == (long)sb - sc && rightBoxes <= latest.D && weights <= latest.C;

        foreach (var expression in facts.Expressions)
        {
            var normalized = expression.Normalized;
            if (BothSides(normalized) is { } both)
            {
                if (Continues((long)both.A - both.D, (long)both.B - both.C, both.D, both.C))
                {
                    passed.Add(both);
                    latest = (both.D, both.C);
                }
                else
                {
                    Begin(both);
                }

                continue;
            }

            var twoStep = TwoStepPattern().Match(normalized);
            if (twoStep.Success)
            {
                // The boxes off the right, and perhaps some weights off both pans first: (a − d)x + c' = b − c + c'.
                var tc = Number(twoStep.Groups[2].Value);
                if (Continues(Number(twoStep.Groups[1].Value), (long)Number(twoStep.Groups[3].Value) - tc, 0, tc))
                {
                    latest = (0, tc);
                }
                else
                {
                    Begin(null);
                }

                continue;
            }

            var product = ProductPattern().Match(normalized);
            if (product.Success)
            {
                if (Continues(Number(product.Groups[1].Value), Number(product.Groups[2].Value), 0, 0))
                {
                    latest = (0, 0);
                }
                else
                {
                    Begin(null);
                }

                continue;
            }

            if (EquationPattern().IsMatch(normalized))
            {
                Begin(null);
                continue;
            }

            var solution = SolutionPattern().Match(normalized);
            if (solution.Success)
            {
                long x = Number(solution.Groups[1].Value);
                if (passed.Contains((a, c, d, b)) && (x * a) + c == (x * d) + b)
                {
                    return new DisclosureDecision(true, DisclosureSource.Expression);
                }

                // x is found, so the working ends: an equation after it begins another.
                Begin(null);
            }
        }

        foreach (var visual in facts.Visuals)
        {
            if (BothSidesVisual(visual) is var (va, vc, vd, vb)
                && d >= 1 && d <= vd && (long)a - d == (long)va - vd
                && c >= 1 && c <= vc && (long)b - c == (long)vb - vc)
            {
                return new DisclosureDecision(true, DisclosureSource.Visual);
            }
        }

        return DisclosureDecision.No;
    }

    /// <summary>The authored <c>a</c>, <c>c</c>, <c>d</c>, and <c>b</c> of a both-sides explorer, or null for another visual.</summary>
    private static (int A, int C, int D, int B)? BothSidesVisual(LessonVisual visual) =>
        visual.Type == "balance-both-sides-explorer"
        && visual.Attributes.TryGetValue("a", out var a)
        && visual.Attributes.TryGetValue("c", out var c)
        && visual.Attributes.TryGetValue("d", out var d)
        && visual.Attributes.TryGetValue("b", out var b)
            ? (a, c, d, b)
            : null;

    /// <summary>
    /// <c>ax + c = dx + b</c> as written, with one box on the right written <c>x</c>, and with no loose weights on the left
    /// written <c>ax = dx + b</c>, as the explorer writes it once they are off (PR 66 review); null for another expression.
    /// </summary>
    private static (int A, int C, int D, int B)? BothSides(string normalized)
    {
        var match = BothSidesPattern().Match(normalized);
        if (!match.Success)
        {
            return null;
        }

        var right = match.Groups[3].Value;
        var left = match.Groups[2].Success ? Number(match.Groups[2].Value) : 0;
        return (Number(match.Groups[1].Value), left, right.Length == 0 ? 1 : Number(right), Number(match.Groups[4].Value));
    }

    private static int Number(string digits) =>
        int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1;

    /// <summary>The two units of area a visual changes between, and how many there are of the larger and of the smaller (specs/106).</summary>
    private static (int From, int To, int Large, int Small)? AreaUnitOf(LessonVisual visual) =>
        visual.Type == QuestionForms.AreaUnit && (Attribute(visual, "a"), Attribute(visual, "b"), Attribute(visual, "c")) is var (a, b, c) && AreaUnits.Supports(a, b, c)
            ? (b, c, AreaUnits.Both(a, b, c).Large, AreaUnits.Both(a, b, c).Small)
            : null;

    /// <summary>Whether an area in another unit is shown on a square so many squares across: as many as are drawn, or as its side says (PR 190 reviews).</summary>
    private static bool SquaresAcross(LessonVisual visual, int across) =>
        AreaUnitOf(visual) is var (from, to, _, _) && (across == AreaUnits.Drawn || across == LengthUnits.Factor(from, to));

    /// <summary>The separator of a list of numbers: a comma and then a space (specs/025).</summary>
    /// <summary>
    /// Units of length (specs/028 FR-005): a visual that shows the same two lengths, either way round, so the ladder from
    /// 3 m to 300 cm answers both 3 m in cm and 300 cm in m. The lesson grammar has no units, so no expression shows a length.
    /// </summary>
    /// <summary>Every angle of a figure, the missing one too, smallest first: a line has two, a triangle and a point three.</summary>
    private static int[] AngleSet(int a, int b, int figure) =>
        (figure == Angles.Line ? new[] { a, Angles.Answer(a, b, figure) } : [a, b, Angles.Answer(a, b, figure)]).Order().ToArray();

    private static DisclosureDecision ForTime(LessonFacts facts, int a, int b, int c)
    {
        // specs/029 FR-005: as for lengths, a visual of the same two times, either way round.
        var asked = new HashSet<(int, int)> { (a, b), (TimeUnits.Answer(a, b, c), c) };
        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.TimeUnit
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
            && TimeUnits.Supports(va, vb, vc) && asked.SetEquals([(va, vb), (TimeUnits.Answer(va, vb, vc), vc)]));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    private static DisclosureDecision ForLength(LessonFacts facts, int a, int b, int c)
    {
        var asked = new HashSet<(int, int)> { (a, b), (LengthUnits.Answer(a, b, c), c) };
        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.LengthUnit
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc)
            && LengthUnits.Supports(va, vb, vc) && asked.SetEquals([(va, vb), (LengthUnits.Answer(va, vb, vc), vc)]))
            // The metres and kilometres of the same hour, 18 000 m = 18 km, in the table of a speed (PR 186 review).
            || facts.Visuals.Any(v => v.Type == QuestionForms.SpeedUnit && SpeedUnit.Supports(Attribute(v, "a"), Attribute(v, "b"))
                && SpeedUnit.Metres(Attribute(v, "a"), Attribute(v, "b")) is var metres && metres % 1000 == 0 && asked.SetEquals([(metres, 1000), (metres / 1000, 1_000_000)]));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>The space between groups of three digits in a large number.</summary>
    [GeneratedRegex(@"(?<=[0-9])(?:\s|\\,)+(?=[0-9]{3}(?![0-9]))", RegexOptions.CultureInvariant)]
    private static partial Regex Thousands();

    [GeneratedRegex(@",\s+", RegexOptions.CultureInvariant)]
    private static partial Regex ListSeparator();

    [GeneratedRegex(@"^x\+([0-9]{1,9})=([0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex EquationPattern();

    /// <summary>
    /// <c>a/b : c/d</c> (specs/060 FR-005), in this order only: the calculation, as <c>3/4 : 2/3</c> or one fraction over the
    /// other; or the first times the second turned over, as <c>3/4 · 3/2</c>, also with the numbers already brought
    /// together, as <c>\frac{3 · 3}{4 · 2}</c>; and any number equal to its result in the same equality; or its visual.
    /// </summary>
    private static DisclosureDecision ForFractionQuotient(LessonFacts facts, int a, int b, int c, int d)
    {
        static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        var (top, bottom) = FractionQuotient.Answer(a, b, c, d);
        string[] tops = [Text($"{a}·{d}"), Text($"{d}·{a}")];
        string[] bottoms = [Text($"{b}·{c}"), Text($"{c}·{b}")];
        string[] calculations =
        [
            Text($"{a}/{b}÷{c}/{d}"), Text($"\\frac{{{a}/{b}}}{{{c}/{d}}}"), Text($"{a}/{b}·{d}/{c}"), Text($"{d}/{c}·{a}/{b}"),
            .. tops.SelectMany(over => bottoms.SelectMany(under => new[] { $"\\frac{{{over}}}{{{under}}}", $"({over})/({under})", $"({over})÷({under})" })),
        ];
        if (c == 1)
        {
            // Turned over, a half is the whole number 2 (PR 143 review).
            calculations = [.. calculations, Text($"{a}/{b}·{d}"), Text($"{d}·{a}/{b}"), .. tops.SelectMany(over => new[] { $"\\frac{{{over}}}{{{b}}}", $"({over})/{b}", $"({over})÷{b}" })];
        }

        // A mixed number loses the space that parts it: 1\frac{1}{8} is read as 11/8.
        var (whole, rest, shared) = (top / bottom, top % bottom, UnlikeFractions.Gcd(top, bottom));
        string[] mixed = whole > 0 && rest > 0 ? [Text($"{whole}{rest}/{bottom}"), Text($"{whole}{rest / shared}/{bottom / shared}")] : [];
        bool Result(string part) => IsNumber(part, top, bottom) || mixed.Contains(part);
        if (facts.Expressions.Select(e => PlainFractions(e).Split('=')).Any(parts => parts.Any(calculations.Contains) && parts.Any(Result)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.FractionQuotient
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && v.Attributes.TryGetValue("c", out var vc) && v.Attributes.TryGetValue("d", out var vd)
            && (va, vb, vc, vd) == (a, b, c, d));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// An amount after several years of growth (specs/091 FR-004): in one equality the lesson writes the last amount and also the first
    /// one, or that after any year between, times the factor once for each year left, as a product or a power; or the last amount as
    /// that before it with the change added or subtracted; or that amount divided back. The factor may be written as 1.05, 105 %, or
    /// 1 + 0.05. Or it has a visual that works out the last year.
    /// </summary>
    private static DisclosureDecision ForRepeatedGrowth(LessonFacts facts, int a, int b, int c)
    {
        var (amounts, factor) = (RepeatedGrowth.Amount(a, b, c), (100 + b) / 100m);
        var (x, last) = (amounts[^1], amounts[^2]);
        // The factor as often as there are years left, with one more number.
        bool Grown(decimal[] numbers, int with, int left) => numbers.Contains(with) && numbers.Length == left + 1 && numbers.Count(n => n == factor) == left;
        bool Shows((decimal Value, decimal[] Numbers)?[] sides) =>
            sides.OfType<(decimal Value, decimal[] Numbers)>().ToArray() is var read
            && amounts[..^1].Where((amount, year) =>
                (read.Any(side => side.Value == x && Grown(side.Numbers, amount, c - year)) && read.Any(side => side.Numbers is [var n] && n == x))
                || (read.Any(side => side.Value == amount && Grown(side.Numbers, x, c - year)) && read.Any(side => side.Numbers is [var n] && n == amount))).Any();
        if (facts.Expressions.Select(e => Factors(Bracketed(Raised(e.Source))).Split('=')).Any(parts => Shows([.. parts.Select(Calculated)])
            || (parts.Any(part => Changes(part, last, x - last)) && parts.Contains(Text($"{x}")))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        // Another number of years, or another start, may work out the same last year.
        return facts.Visuals.Any(v => GrowthOver(v) is var (first, rate, years) && rate == b
                && RepeatedGrowth.Amount(first, rate, years) is var shown && shown.Zip(shown.Skip(1)).Contains((last, x)))
            ? new DisclosureDecision(true, DisclosureSource.Visual)
            : DisclosureDecision.No;
    }

    /// <summary>The amount, the percent, and the years of a visual of growth, if it can be shown (specs/091).</summary>
    private static (int A, int B, int C)? GrowthOver(LessonVisual v) =>
        v.Type == QuestionForms.RepeatedGrowth && Attribute(v, "a") is int a && Attribute(v, "b") is int b && Attribute(v, "c") is int c && RepeatedGrowth.Supports(a, b, c) ? (a, b, c) : null;

    /// <summary>
    /// Growth factors as decimals, and powers of them as products: (1+0.05)^2, (1+5÷100)^2, 105%^2, and ((100+5)÷(100))^2 are
    /// (1.05·1.05). Only sums and quotients of numbers below 1000 in brackets are worked out, from the innermost, so no amount is.
    /// </summary>
    private static string Factors(string bracketed)
    {
        var text = bracketed;
        for (var before = string.Empty; before != text;)
        {
            before = text;
            text = SmallSum().Replace(text, match =>
            {
                var total = 0m;
                foreach (var term in match.Groups["term"].Captures.Select(term => term.Value))
                {
                    var parts = term.TrimStart('+', '-').Split('÷').Select(n => decimal.Parse(n.TrimEnd('%'), CultureInfo.InvariantCulture) / (n.EndsWith('%') ? 100 : 1)).ToArray();
                    if (parts.Skip(1).Contains(0))
                    {
                        return match.Value;
                    }

                    var value = parts.Aggregate((n, by) => n / by);
                    total += term[0] == '-' ? -value : value;
                }

                return total > 0 ? total.ToString("0.#########", CultureInfo.InvariantCulture) : match.Value;
            });
        }

        return SmallPower().Replace(text, match => $"({string.Join('·', Enumerable.Repeat(match.Groups["base"].Value, match.Groups["n"].Value[0] - '0'))})");
    }

    /// <summary>Whether a side is one amount with a change added or subtracted, worked out or not: 2100+105, 2100+2100·5% (PR 174 review).</summary>
    private static bool Changes(string side, int amount, int change)
    {
        var depth = 0;
        for (var i = 0; i < side.Length; i++)
        {
            depth += side[i] == '(' ? 1 : side[i] == ')' ? -1 : 0;
            if (depth == 0 && i > 0 && (side[i] is '+' or '-'))
            {
                var sign = side[i] == '-' ? -1 : 1;
                return Calculated(side[..i]) is var (first, _) && Calculated(side[(i + 1)..]) is var (second, _)
                    && ((first == amount && sign * second == change) || (sign == 1 && second == amount && first == change));
            }
        }

        return false;
    }

    /// <summary>Numbers below 1000, or quotients of them, added and subtracted in brackets: (1+0.05), (100%-5%), (1+5÷100), (105÷100).</summary>
    [GeneratedRegex(@"\((?<term>[0-9]{1,3}(?:\.[0-9]{1,9})?%?(?:÷[0-9]{1,3}(?:\.[0-9]{1,9})?%?)?)(?<term>[-+][0-9]{1,3}(?:\.[0-9]{1,9})?%?(?:÷[0-9]{1,3}(?:\.[0-9]{1,9})?%?)?){0,3}\)", RegexOptions.CultureInvariant)]
    private static partial Regex SmallSum();

    [GeneratedRegex(@"(?<base>(?<![0-9.])[0-9]{1,3}(?:\.[0-9]{1,6})?%?|\([0-9.%]{1,12}\))\^\{?(?<n>[1-5])\}?(?![0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex SmallPower();

    /// <summary>
    /// The growth factor of a change in percent (specs/090 FR-004): in one equality the lesson writes the factor as a decimal and also
    /// the change added to or subtracted from the whole, as 100 % + 25 %, 1 + 0.25, or (100 + 25) : 100, or what that comes to, as
    /// 125 % or 125 : 100; or it has a visual of the same change, or shows the last division or subtraction as a lesson on it would.
    /// </summary>
    private static DisclosureDecision ForGrowthFactor(LessonFacts facts, int a, int b)
    {
        static string Bare(string part) => PlainFractions(part).Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal);
        static bool IsHundredths(string part, int n) => part == Text($"{n}%") || part == Text($"{n}÷100") || IsNumber(part, n, DecimalSum.One);
        var (after, sign) = (GrowthFactor.After(a, b), b == GrowthFactor.Down ? '-' : '+');
        string[] together = [Text($"{DecimalSum.One}{sign}{a}"), .. b == GrowthFactor.Down ? Array.Empty<string>() : [Text($"{a}+{DecimalSum.One}")]];
        bool Factor(string part) => IsNumber(part, after, DecimalSum.One) && !part.Contains('/', StringComparison.Ordinal);
        bool Asked(string part) => part == Text($"{after}%") || part == Text($"{after}/100") || part == Text($"{after}÷100")
            || together.Any(sum => part == $"{sum}%" || part == $"{sum}/100" || part == $"{sum}÷100" || part == $"\\frac{{{sum}}}{{100}}")
            || (part.Split(sign) is [var p, var q] && ((IsHundredths(p, DecimalSum.One) && IsHundredths(q, a)) || (sign == '+' && IsHundredths(q, DecimalSum.One) && IsHundredths(p, a))));
        // As for a division, the factor times 100 with its result shows it too.
        bool Checked(string part) => part.Split('·') is [var p, var q] && ((Factor(p) && q is "100" or "100%") || (p is "100" or "100%" && Factor(q)));
        if (facts.Expressions.Select(e => LessonFacts.Normalize(e.Source.Replace("\\%", "%", StringComparison.Ordinal)).Split('=').Select(Bare).ToArray())
            .Any(parts => (parts.Any(Factor) && parts.Any(Asked)) || (parts.Any(Checked) && parts.Any(part => part == Text($"{after}") || part == Text($"{after}%")))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        // The first step of several years of growth gives the factor of one (specs/091).
        if (facts.Visuals.Any(v => (v.Type == QuestionForms.GrowthFactor && (Attribute(v, "a"), Attribute(v, "b")) == (a, b))
            || (GrowthOver(v) is var (_, rate, _) && rate == (b == GrowthFactor.Down ? -a : a))))
        {
            return new DisclosureDecision(true, DisclosureSource.Visual);
        }

        // Only their visuals: an equality must have the factor as a decimal, which 125 : 100 = 5/4 has not (PR 173 review).
        facts = facts with { Expressions = [] };
        var divided = ForDecimals(facts, QuestionForms.PlaceQuotient, after * DecimalSum.One, DecimalSum.One * DecimalSum.One);
        return divided.Discloses || b == GrowthFactor.Up ? divided : ForDecimals(facts, QuestionForms.DecimalDifference, DecimalSum.One, a);
    }

    /// <summary>
    /// <c>a + b</c> for two decimals in hundredths (specs/061 FR-006): the two numbers added in either order, each written
    /// in any way, as <c>0,3 + 0,25</c>, <c>(0.30 + 0.25)</c>, or as fractions or mixed numbers, and any number equal to their sum in the same
    /// equality; or a visual for the same two numbers in either order. <c>a − b</c> (specs/062 FR-005) is the same,
    /// but in its own order only, <c>a · b</c> (specs/063 FR-005, specs/067 FR-005) in either, and
    /// <c>a : b</c> (specs/064 FR-005, specs/068 FR-005) in its own, also written as a fraction, <c>\frac{1,2}{0,3}</c> or <c>1,2/0,3</c>, or as the answer times <c>b</c>.
    /// </summary>
    private static DisclosureDecision ForDecimals(LessonFacts facts, string form, int a, int b)
    {
        // With nothing but one operation in a part, its brackets change nothing (PR 144 review).
        static string Bare(string part) => PlainFractions(part).Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal);
        var (sign, top, bottom) = form switch
        {
            QuestionForms.DecimalDifference => ('-', a - b, DecimalSum.One),
            QuestionForms.DecimalProduct or QuestionForms.DecimalShift => ('·', a * b, DecimalSum.One * DecimalSum.One),
            QuestionForms.DecimalQuotient or QuestionForms.PlaceQuotient => ('÷', a, b),
            _ => ('+', a + b, DecimalSum.One),
        };
        var division = form is QuestionForms.DecimalQuotient or QuestionForms.PlaceQuotient;
        var ordered = division || form == QuestionForms.DecimalDifference;
        string[] Operands(string part)
        {
            if (!division)
            {
                return Bare(part).Split(sign);
            }

            var written = Bare(StackedDivision().Replace(BracketedDivision().Replace(part, "÷"), "$1÷$2"));
            return written.Split(written.Contains(sign, StringComparison.Ordinal) ? sign : '/');
        }

        bool Asked(string part) => Operands(part) is [var p, var q]
            && ((IsNumber(p, a, DecimalSum.One) && IsNumber(q, b, DecimalSum.One)) || (!ordered && IsNumber(p, b, DecimalSum.One) && IsNumber(q, a, DecimalSum.One)));
        // As for a : b in whole numbers, the answer times b with its result shows it too.
        bool Checked(string part) => Bare(part).Split('·') is [var p, var q]
            && ((Result(p) && IsNumber(q, b, DecimalSum.One)) || (IsNumber(p, b, DecimalSum.One) && Result(q)));
        // The division itself, written as a fraction, is not its own result: 35/10 alone shows no answer (PR 151 review).
        bool Result(string part) => !(division && Asked(part)) && IsNumber(Bare(part), top, bottom);
        if (facts.Expressions.Select(e => LessonFacts.Normalize(Improper(e.Source)).Split('='))
            .Any(parts => (parts.Any(Asked) && parts.Any(Result)) || (division && parts.Any(Checked) && parts.Any(part => IsNumber(Bare(part), a, DecimalSum.One)))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type == form
            && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && ((va, vb) == (a, b) || (!ordered && (va, vb) == (b, a))));
        // A circle with a diameter of 10 cm works out 3.14 · 10 = 31.4, and so 31.4 : 10 (specs/076).
        shown |= facts.Visuals.Any(v => CircleDiameter(v) is int d && (division
            ? (a, b) == (CircleCircumference.Pi * d, d * DecimalSum.One)
            : form == QuestionForms.DecimalShift && (a, b) == (CircleCircumference.Pi, d * DecimalSum.One)));
        // A number in standard form starts with the number in front times 10, or over 10 (specs/086).
        shown |= form is QuestionForms.DecimalShift or QuestionForms.PlaceQuotient && b == DecimalShift.Ten && facts.Visuals.Any(v => StandardFormOf(v) is var (tenths, exponent) && tenths * 10 == a && exponent < 0 == division);
        // A map's scale works out 6 · 0.5 = 3, and so 3 : 0.5 and 3 : 6 (specs/082).
        shown |= facts.Visuals.Any(v => ScaleOf(v) is var (paper, scale) && ScaleDivisions(paper, scale).Any(d => division
            ? (a, b) == (d.Real, d.By)
            : form is QuestionForms.DecimalProduct or QuestionForms.DecimalShift && (a, b) == (d.By, d.Other)));
        if (division)
        {
            // So does the answer times b, the check drawn as an area (PR 147 review) or in a table of places, and a/b drawn as a decimal.
            shown |= facts.Visuals.Any(v => ShowsDivision(v, a, b, DecimalQuotient.Answer(a, b))
                || (v.Type == QuestionForms.WholeByFraction && v.Attributes.TryGetValue("a", out var whole) && v.Attributes.TryGetValue("b", out var over) && v.Attributes.TryGetValue("c", out var under)
                    && WholeByFraction.Supports(whole, over, under) && whole * DecimalSum.One == a && over * DecimalSum.One == b * under) // 2 : 1/2 for 2 : 0.5 (specs/075)
                || (a % DecimalSum.One == 0 && b % DecimalSum.One == 0 && ShowsFraction(v, a / DecimalSum.One, b / DecimalSum.One)));
        }

        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// <c>a/b</c> as a decimal (specs/065 FR-005): the lesson writes the fraction, as such, as a division, or as a mixed number,
    /// equal to its decimal; or the decimal times <c>b</c> equal to <c>a</c>; or has a visual that shows the same fraction with
    /// its decimal, or either calculation (PR 151 review). An equal fraction, as 6/8 for 3/4, is another question.
    /// </summary>
    private static DisclosureDecision ForFractionDecimal(LessonFacts facts, int a, int b)
    {
        static string Bare(string part) => PlainFractions(part).Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal);
        bool Decimal(string part) => DecimalPattern().IsMatch(part) && IsNumber(part, a, b);
        string[] asked = [Text($"{a}/{b}"), Text($"{a}÷{b}")];
        bool Checked(string part) => Bare(part).Split('·') is [var p, var q]
            && ((Decimal(p) && IsNumber(q, b, 1)) || (Decimal(q) && IsNumber(p, b, 1)));
        if (facts.Expressions.Select(e => LessonFacts.Normalize(Improper(e.Source)).Split('='))
            .Any(parts => (parts.Any(part => asked.Contains(Bare(part))) && parts.Any(part => Decimal(Bare(part)))) || (parts.Any(Checked) && parts.Any(part => IsNumber(Bare(part), a, 1)))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => ShowsFraction(v, a, b) || ShowsDivision(v, a * DecimalSum.One, b * DecimalSum.One, FractionDecimal.Answer(a, b)));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// Whether the steps of a visual write <c>a/b</c> beside its decimal: as the fraction asked about, or as the tenths or
    /// hundredths it is cut into, as 7/20 = 35/100 = 0.35; or as the decimal asked about, or that fraction in lowest terms.
    /// </summary>
    private static bool ShowsFraction(LessonVisual v, int a, int b)
    {
        if (!v.Attributes.TryGetValue("a", out var va) || !v.Attributes.TryGetValue("b", out var vb))
        {
            return false;
        }

        return v.Type switch
        {
            QuestionForms.FractionDecimal => (va, vb) == (a, b) || (FractionDecimal.Supports(va, vb) && (va * (FractionDecimal.Cells(vb) / vb), FractionDecimal.Cells(vb)) == (a, b)),
            QuestionForms.DecimalFraction => (va, vb) == (a, b) || (DecimalFraction.Supports(va, vb) && DecimalFraction.Lowest(va, vb) == (a, b)),
            _ => false,
        };
    }

    /// <summary>The percent after the change that a visual of a growth factor divides by 100, if it can be shown (specs/090).</summary>
    private static int? GrowthOf(LessonVisual v) =>
        v.Type == QuestionForms.GrowthFactor && Attribute(v, "a") is int a && Attribute(v, "b") is int b && GrowthFactor.Supports(a, b) ? GrowthFactor.After(a, b) : null;

    /// <summary>Whether a visual works <c>a : b = x</c>, or its check <c>x · b = a</c>, all three in hundredths.</summary>
    private static bool ShowsDivision(LessonVisual v, int a, int b, int x) =>
        v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
        && (v.Type is QuestionForms.DecimalQuotient or QuestionForms.PlaceQuotient ? (va, vb) == (a, b)
            : v.Type == QuestionForms.GrowthFactor ? GrowthOf(v) is int after && (a, b) == (after * DecimalSum.One, DecimalSum.One * DecimalSum.One) // 125 : 100 (specs/090)
            : v.Type is QuestionForms.DecimalProduct or QuestionForms.DecimalShift && ((va, vb) == (x, b) || (va, vb) == (b, x)));

    /// <summary>
    /// A decimal as a fraction (specs/066 FR-005): the lesson writes the decimal equal to a fraction, a division, or a mixed
    /// number of the same value, in lowest terms or not; or has a visual of the same decimal, or of a fraction or a division of whole numbers equal to it.
    /// </summary>
    private static DisclosureDecision ForDecimalFraction(LessonFacts facts, int a, int b)
    {
        static string Bare(string part) => PlainFractions(part).Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal).Replace('÷', '/');
        bool Same(string part, bool fraction) => part.Contains('/', StringComparison.Ordinal) == fraction && IsNumber(part, a, b);
        if (facts.Expressions.Select(e => LessonFacts.Normalize(Improper(e.Source)).Split('=').Select(Bare).ToArray())
            .Any(parts => parts.Any(part => Same(part, fraction: false)) && parts.Any(part => Same(part, fraction: true))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
            && (v.Type is QuestionForms.DecimalFraction or QuestionForms.FractionDecimal || (v.Type == QuestionForms.PlaceQuotient && va % DecimalSum.One == 0))
            && (long)va * b == (long)a * vb)
            || facts.Visuals.Any(v => GrowthOf(v) is int after && after * b == a * DecimalSum.One); // 85 : 100 = 0.85 (specs/090)
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>One number over another, each a fraction or a decimal, as in <c>\frac{1{,}2}{0{,}3}</c>.</summary>
    [GeneratedRegex(@"\\frac\{([0-9]+(?:(?:[.,]|\{,\})[0-9]+)?(?:/[0-9]+)?)\}\{([0-9]+(?:(?:[.,]|\{,\})[0-9]+)?(?:/[0-9]+)?)\}", RegexOptions.CultureInvariant)]
    private static partial Regex StackedDivision();

    /// <summary>A slash beside a bracket, as in <c>(12/10)/(3/10)</c> or <c>2/(4/10)</c>, which divides what it holds (PR 147 review).</summary>
    [GeneratedRegex(@"(?<=\))/|/(?=(?:\\left)?\()", RegexOptions.CultureInvariant)]
    private static partial Regex BracketedDivision();

    /// <summary>
    /// A mixed number as one fraction (specs/070 FR-005): the lesson writes the mixed number, the sum it stands for, or the
    /// calculation of all its parts, equal to a fraction or a division of the same value; or has a visual of the same number, either way.
    /// </summary>
    private static DisclosureDecision ForMixedFraction(LessonFacts facts, int a, int b, int c)
    {
        static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
        static string Bare(string part) => part.Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal).Replace('÷', '/');

        var top = MixedFraction.Answer(a, b, c).Numerator;
        string[] wholes = [Text($"{a}"), Text($"{a * c}/{c}"), string.Join('+', Enumerable.Repeat(Text($"{c}/{c}"), a)), string.Join('+', Enumerable.Repeat("1", a))];
        string[] tops = [Text($"{a}·{c}+{b}"), Text($"{c}·{a}+{b}"), Text($"{b}+{a}·{c}"), Text($"{b}+{c}·{a}"), Text($"{a * c}+{b}"), Text($"{b}+{a * c}")];
        string[] calculations =
        [
            .. wholes.SelectMany(w => new[] { Text($"{w}+{b}/{c}"), Text($"{b}/{c}+{w}") }),
            .. tops.SelectMany(over => new[] { Text($"\\frac{{{over}}}{{{c}}}"), Text($"{over}/{c}") }),
        ];

        // Brackets are left out of both, as in (2 + 3/4) = 11/4 and ((2 · 4) + 3)/4 = 11/4 (PR 153 review).
        bool Asked(string part) =>
            calculations.Contains(Bare(PlainFractions(LessonFacts.Normalize(part))))
            || (MixedNumber().IsMatch(part) && Bare(PlainFractions(LessonFacts.Normalize(Improper(part)))) is var value && value.Contains('/', StringComparison.Ordinal) && IsNumber(value, top, c));
        bool Fraction(string part) =>
            !MixedNumber().IsMatch(part) && Bare(PlainFractions(LessonFacts.Normalize(part))) is var value && value.Contains('/', StringComparison.Ordinal) && IsNumber(value, top, c);
        if (facts.Expressions.Select(e => e.Source.Split('=')).Any(parts => parts.Any(Asked) && parts.Any(Fraction)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return ShowsMixed(facts, a, b, c) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// A whole number times a fraction (specs/073 FR-004): the lesson writes the product, in either order, as a repeated sum, or
    /// with the numbers brought together over the denominator, equal to any fraction or mixed number of its value; or has a
    /// visual of the same product, or of the sum that two times the fraction is.
    /// </summary>
    private static DisclosureDecision ForFractionTimes(LessonFacts facts, int a, int b, int c)
    {
        static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
        static string Repeated(string term, int times) => string.Join('+', Enumerable.Repeat(term, times));

        var top = FractionTimes.Answer(a, b, c).Numerator;
        var fraction = Text($"{b}/{c}");
        string[] tops = [Text($"{a}·{b}"), Text($"{b}·{a}"), Repeated(Text($"{b}"), a)];
        string[] calculations =
        [
            Text($"{a}·{fraction}"), Text($"{fraction}·{a}"), Text($"{a}/1·{fraction}"), Text($"{fraction}·{a}/1"), Repeated(fraction, a),
            .. tops.SelectMany(over => new[] { $"\\frac{{{over}}}{{{c}}}", Text($"({over})/{c}"), Text($"({over})÷{c}") }),
        ];
        var asked = calculations.Concat(calculations.Select(calculation => $"({calculation})")).ToHashSet(StringComparer.Ordinal);
        if (facts.Expressions.Select(e => PlainFractions(LessonFacts.Normalize(Improper(e.Source))).Split('=')).Any(parts => parts.Any(asked.Contains) && parts.Any(part => IsNumber(part, top, c)))
            || facts.Expressions.Select(BareParts).Any(parts => Shares(parts, top, c, a) && parts.Any(part => IsNumber(part, b, c)))) // 6/7 : 3 = 2/7 (specs/074)
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => ShowsTimes(v, a, b, c)
            || ShowsShare(v, (va, vb, vc) => vc == a && va * c == top * vb)
            || (a == 2 && v.Type == QuestionForms.FractionSum && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc) && (va, vb, vc) == (b, b, c)));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// Whether a visual of a whole number times a fraction is drawn, and so counts its parts: 4 · 3/8 gives 4 · 3 = 12 on its
    /// way (specs/073).
    /// </summary>
    private static bool CountsParts(LessonVisual v) =>
        v.Attributes.TryGetValue("a", out var a) && v.Attributes.TryGetValue("b", out var b) && v.Attributes.TryGetValue("c", out var c) && FractionTimes.Supports(a, b, c);

    /// <summary>Whether a visual steps through <c>a · b/c</c> (specs/073).</summary>
    private static bool ShowsTimes(LessonVisual v, int a, int b, int c) =>
        v.Type == QuestionForms.FractionTimes && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc) && (va, vb, vc) == (a, b, c);

    /// <summary>
    /// A fraction divided by a whole number (specs/074 FR-004): the lesson writes the division, the fraction times one of the
    /// shares, or the numbers brought together, equal to the answer, or the shares put together again equal to the fraction; or
    /// has a visual of the same division, or of a multiplication that gives it. Brackets are left out before comparing.
    /// </summary>
    private static DisclosureDecision ForFractionShare(LessonFacts facts, int a, int b, int c)
    {
        static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        var (top, bottom) = FractionShare.Answer(a, b, c);
        string[] bottoms = [Text($"{b}·{c}"), Text($"{c}·{b}")];
        HashSet<string> asked =
        [
            Text($"{a}/{b}÷{c}/1"), Text($"\\frac{{{a}/{b}}}{{{c}}}"), Text($"{a}/{b}·1/{c}"), Text($"1/{c}·{a}/{b}"),
            .. bottoms.SelectMany(under => new[] { Text($"\\frac{{{a}}}{{{under}}}"), Text($"{a}/{under}"), Text($"{a}÷{under}") }),
            Text($"\\frac{{{a}÷{c}}}{{{b}}}"), Text($"\\frac{{{a}/{c}}}{{{b}}}"), Text($"{a}÷{c}/{b}"), Text($"{a}/{c}/{b}"),
        ];
        bool Result(string part) => IsNumber(part, top, bottom);
        bool Again(string part) => part.Split('·') is [var one, var other]
            ? (one == Text($"{c}") && Result(other)) || (other == Text($"{c}") && Result(one))
            : part.Split('+') is var terms && terms.Length == c && terms.All(Result);
        if (facts.Expressions.Select(BareParts).Any(parts =>
            ((parts.Any(asked.Contains) || Shares(parts, a, b, c)) && parts.Any(Result)) || (parts.Any(Again) && parts.Any(part => IsNumber(part, a, b)))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => ShowsShare(v, (va, vb, vc) => (va, vb, vc) == (a, b, c)) || (v.Attributes.TryGetValue("a", out var one) && v.Attributes.TryGetValue("b", out var two) && v.Attributes.TryGetValue("c", out var three) && v.Type switch
        {
            QuestionForms.FractionTimes => FractionTimes.Supports(one, two, three) && one == c && two * bottom == top * three,
            QuestionForms.FractionProduct => v.Attributes.TryGetValue("d", out var four) && ((one, two, three, four) == (a, b, 1, c) || (one, two, three, four) == (1, c, a, b)),
            _ => false,
        }));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>The parts of an equation, with every mixed number as one fraction and without brackets.</summary>
    private static string[] BareParts(LessonExpression e) =>
        PlainFractions(LessonFacts.Normalize(Improper(e.Source))).Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal).Split('=');

    /// <summary>Whether a part of an equation divides a fraction worth <c>a/b</c> by <c>c</c>, whichever sign or line it uses (specs/074).</summary>
    private static bool Shares(string[] parts, int a, int b, int c) =>
        parts.Any(part => DividedByWhole().Match(part) is { Success: true } match && Number(match.Groups["shares"].Value) == c && IsNumber(match.Groups["whole"].Value, a, b));

    /// <summary>
    /// A number or a fraction divided by a whole number, as in <c>3/4÷2</c>; a fraction may also be divided with a slash, as in
    /// <c>(3/4)/2</c> without its brackets, or stand over the whole number (PR 157 review).
    /// </summary>
    [GeneratedRegex(@"^(?:(?<whole>[^÷]+)÷(?<shares>[0-9]+)|(?<whole>[0-9]+/[0-9]+)/(?<shares>[0-9]+)|\\frac\{(?<whole>[0-9]+/[0-9]+)\}\{(?<shares>[0-9]+)\})$", RegexOptions.CultureInvariant)]
    private static partial Regex DividedByWhole();

    /// <summary>Whether a visual steps through a division <c>a/b : c</c> that fits (specs/074).</summary>
    private static bool ShowsShare(LessonVisual v, Func<int, int, int, bool> fits) =>
        v.Type == QuestionForms.FractionShare && v.Attributes.TryGetValue("a", out var a) && v.Attributes.TryGetValue("b", out var b) && v.Attributes.TryGetValue("c", out var c) && FractionShare.Supports(a, b, c) && fits(a, b, c);

    /// <summary>
    /// The multiplication of whole numbers a visual of a fraction divided by a whole number writes on its way (specs/074): the
    /// shaded parts shared, 6 : 3 = 2, or all the parts counted, 4 · 2 = 8.
    /// </summary>
    private static (int Product, int One, int Other)? ShareFact(LessonVisual v) =>
        v.Attributes.TryGetValue("a", out var a) && v.Attributes.TryGetValue("b", out var b) && v.Attributes.TryGetValue("c", out var c) && FractionShare.Supports(a, b, c)
            ? FractionShare.Cuts(a, c) ? (b * c, b, c) : (a, a / c, c)
            : null;

    /// <summary>
    /// A whole number divided by a fraction (specs/075 FR-004): the lesson writes the division, or the whole number times the
    /// fraction turned over, equal to the answer, or the fraction that many times equal to the whole number; or has a visual of
    /// the same division, or of that fraction of the answer. Brackets are left out before comparing.
    /// </summary>
    private static DisclosureDecision ForWholeByFraction(LessonFacts facts, int a, int b, int c)
    {
        static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        var (top, bottom) = WholeByFraction.Answer(a, b, c);
        string[] tops = [Text($"{a}·{c}"), Text($"{c}·{a}")];
        HashSet<string> asked = [.. tops.SelectMany(over => new[] { Text($"\\frac{{{over}}}{{{b}}}"), Text($"{over}/{b}"), Text($"{over}÷{b}") })];
        bool Divides(string part) => DividedByFraction().Match(part) is { Success: true } match && IsNumber(match.Groups["whole"].Value, a, 1) && IsNumber(match.Groups["by"].Value, b, c);
        // The fraction turned over: 2 · 4/3, or 2/1 · 4/3 (PR 158 review). Turned over, 1/4 is 4, and must be written as 4/1.
        bool TurnedOver(string factor) => IsNumber(factor, c, b) && (b > 1 || factor.Contains('/', StringComparison.Ordinal));
        bool Multiplies(string part) => part.Split('·') is [var one, var other] && ((IsNumber(one, a, 1) && TurnedOver(other)) || (TurnedOver(one) && IsNumber(other, a, 1)));
        bool Result(string part) => IsNumber(part, top, bottom);
        bool Again(string part) => part.Split('·') is [var one, var other]
            ? (IsNumber(one, b, c) && Result(other)) || (Result(one) && IsNumber(other, b, c))
            : bottom == 1 && part.Split('+') is var terms && terms.Length == top && terms.All(term => IsNumber(term, b, c));
        if (facts.Expressions.Select(BareParts).Any(parts =>
            (parts.Any(part => asked.Contains(part) || Divides(part) || Multiplies(part)) && parts.Any(Result)) || (parts.Any(Again) && parts.Any(part => IsNumber(part, a, 1)))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        var shown = facts.Visuals.Any(v => v.Type == QuestionForms.WholeByFraction && v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb) && v.Attributes.TryGetValue("c", out var vc) && (va, vb, vc) == (a, b, c))
            || (bottom == 1 && Shares(facts).Any(s => s.Whole == top && s.Taken * c == s.Parts * b))
            // The same division in decimals, as 2 : 0.5 for 2 : 1/2 (PR 158 review).
            || (b * DecimalSum.One % c == 0 && top * DecimalSum.One % bottom == 0
                && facts.Visuals.Any(v => ShowsDivision(v, a * DecimalSum.One, b * DecimalSum.One / c, top * DecimalSum.One / bottom)));
        return shown ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>A number divided by a fraction, without brackets, as <c>2÷3/4</c>, <c>2/3/4</c> for 2/(3/4), or one over the other.</summary>
    [GeneratedRegex(@"^(?:(?<whole>[^÷]+)÷(?<by>[^÷]+)|(?<whole>[0-9]+)/(?<by>[0-9]+/[0-9]+)|\\frac\{(?<whole>[^{}]+)\}\{(?<by>[^{}]+)\})$", RegexOptions.CultureInvariant)]
    private static partial Regex DividedByFraction();

    /// <summary>
    /// The multiplications of whole numbers a visual of a whole number divided by a fraction works out on its way (specs/075):
    /// all the parts, 4 · 3 = 12, and, when the fraction fits a whole number of times, those parts shared, 12 : 2 = 6.
    /// </summary>
    private static (int Product, int One, int Other)[] FitFacts(LessonVisual v) =>
        !v.Attributes.TryGetValue("a", out var a) || !v.Attributes.TryGetValue("b", out var b) || !v.Attributes.TryGetValue("c", out var c) || !WholeByFraction.Supports(a, b, c) ? []
            : b > 1 && WholeByFraction.Fits(a, b, c) ? [(a * c, a, c), (a * c, b, a * c / b)]
            : [(a * c, a, c)];

    /// <summary>
    /// A fraction in lowest terms (specs/072 FR-004): the lesson writes the fraction, or both its numbers divided by the same
    /// number, equal to the answer; or has a visual whose working writes both fractions.
    /// </summary>
    private static DisclosureDecision ForSimplifyFraction(LessonFacts facts, int a, int b)
    {
        static string Bare(string part) => PlainFractions(part).Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal).Replace('÷', '/');

        var (top, bottom) = SimplifyFraction.Answer(a, b);
        var (asked, answer) = (FractionMixed.Written(a, b), FractionMixed.Written(top, bottom));
        bool Divided(string part) =>
            DividedFraction().Match(part) is { Success: true } match
            && match.Groups["by"].Value == match.Groups["same"].Value
            && FractionMixed.Written(a, b) == $"{match.Groups["top"].Value}/{match.Groups["bottom"].Value}";
        if (facts.Expressions.Select(e => e.Normalized.Split('='))
            .Any(parts => parts.Any(part => Bare(part) == answer) && parts.Any(part => Bare(part) == asked || Divided(part.Replace("\\left", string.Empty, StringComparison.Ordinal).Replace("\\right", string.Empty, StringComparison.Ordinal).Replace("\\div", "/", StringComparison.Ordinal).Replace('÷', '/')))))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return facts.Visuals.Any(v => WrittenInLowestTerms(v).Contains((a, b))) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// The fractions a visual's working writes beside the same fraction in lowest terms: the one it simplifies, as an answer or
    /// a part of a price is, or the one it cuts into more parts, over a common denominator or as tenths.
    /// </summary>
    private static (int Top, int Bottom)[] WrittenInLowestTerms(LessonVisual v)
    {
        if (!v.Attributes.TryGetValue("a", out var a) || !v.Attributes.TryGetValue("b", out var b) || b < 1)
        {
            return [];
        }

        (int C, int D)? second = v.Attributes.TryGetValue("c", out var c) && v.Attributes.TryGetValue("d", out var d) && d >= 1 ? (c, d) : null;
        (int, int)[] OverCommon(int over, int under) => UnlikeFractions.Rewritten(a, b, over, under) is var (parts, first, other) ? [(first, parts), (other, parts)] : [];
        return v.Type switch
        {
            QuestionForms.SimplifyFraction or QuestionForms.DecimalFraction or QuestionForms.FindPercent => [(a, b)],
            QuestionForms.EqualFraction when v.Attributes.TryGetValue("c", out var into) && (long)a * into % b == 0 => Reduced((a, b), ((int)((long)a * into / b), into)),
            "equal-fractions-explorer" when EqualFractionsExplorer.Supports(a, b) => Reduced([.. EqualFractionsExplorer.States(a, b).Select(s => (s.Numerator, s.Denominator))]),
            QuestionForms.FractionDecimal when FractionDecimal.Supports(a, b) => Reduced((a, b), (a * (FractionDecimal.Cells(b) / b), FractionDecimal.Cells(b))),
            QuestionForms.Probability => [(a, Probability.Total(a, b))],
            QuestionForms.CutPercent => [(a - b, a)],
            QuestionForms.RisePercent => [(b - a, a)],
            QuestionForms.UnlikeFractionSum or QuestionForms.UnlikeFractionDifference when second is var (over, under) => OverCommon(over, under),
            QuestionForms.WholeByFraction when v.Attributes.TryGetValue("c", out var pieces) && WholeByFraction.Supports(a, b, pieces) && !WholeByFraction.Fits(a, b, pieces) => [WholeByFraction.Answer(a, b, pieces)],
            QuestionForms.FractionShare when v.Attributes.TryGetValue("c", out var shares) && FractionShare.Supports(a, b, shares) => [FractionShare.Answer(a, b, shares)],
            QuestionForms.FractionTimes when v.Attributes.TryGetValue("c", out var parts) && FractionTimes.Supports(a, b, parts) => [FractionTimes.Answer(a, b, parts)],
            QuestionForms.FractionProduct when second is var (over, under) => [FractionProduct.Answer(a, b, over, under)],
            QuestionForms.FractionQuotient when second is var (over, under) => [FractionQuotient.Answer(a, b, over, under), .. OverCommon(over, under)],
            _ => [],
        };
    }

    /// <summary>Equal fractions shown together, when the one in lowest terms is among them.</summary>
    private static (int, int)[] Reduced(params (int Top, int Bottom)[] shown) =>
        shown.Any(f => CommonFactors.Gcd(f.Top, f.Bottom) == 1) ? shown : [];

    /// <summary>Both numbers of a fraction divided, as in <c>\frac{8 : 4}{12 : 4}</c> or <c>(8 : 4)/(12 : 4)</c>, with or without more brackets, once the division signs are slashes.</summary>
    [GeneratedRegex(@"^\(*\\frac\{\(*(?<top>[0-9]{1,4})/(?<by>[0-9]{1,4})\)*\}\{\(*(?<bottom>[0-9]{1,4})/(?<same>[0-9]{1,4})\)*\}\)*$|^\(+(?<top>[0-9]{1,4})/(?<by>[0-9]{1,4})\)+/\(+(?<bottom>[0-9]{1,4})/(?<same>[0-9]{1,4})\)+$", RegexOptions.CultureInvariant)]
    private static partial Regex DividedFraction();

    /// <summary>
    /// A fraction as a mixed number (specs/071 FR-005): the lesson writes the fraction, or a division of the same value, equal to
    /// a mixed number whose fraction is less than 1, or to the sum it stands for; or has a visual of the same number, either way.
    /// </summary>
    private static DisclosureDecision ForFractionMixed(LessonFacts facts, int a, int b)
    {
        static string Bare(string part) => part.Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal).Replace('÷', '/');
        static string Plain(string part) => Bare(PlainFractions(LessonFacts.Normalize(part)));
        static bool Proper(Match mixed) => mixed.Success && int.Parse(mixed.Groups["top"].Value, CultureInfo.InvariantCulture) < int.Parse(mixed.Groups["bottom"].Value, CultureInfo.InvariantCulture);

        var (w, r) = FractionMixed.Answer(a, b);
        bool Fraction(string text) => text.Contains('/', StringComparison.Ordinal) && IsNumber(text, a, b);
        bool Asked(string part) => !MixedNumber().IsMatch(part) && Fraction(Plain(part));
        bool Wholes(string text) => !text.Contains('/', StringComparison.Ordinal) && IsNumber(text, w, 1); // 8/4 names no wholes yet
        bool Sum(string part) => Plain(part).Split('+') is [var one, var other] && ((Wholes(one) && IsNumber(other, r, b)) || (IsNumber(one, r, b) && Wholes(other)));
        bool Answer(string part) => MixedNumber().IsMatch(part) ? Proper(MixedNumber().Match(part)) && Fraction(Plain(Improper(part))) : Sum(part);
        if (facts.Expressions.Select(e => e.Source.Split('=')).Any(parts => parts.Any(Asked) && parts.Any(Answer)))
        {
            return new DisclosureDecision(true, DisclosureSource.Expression);
        }

        return ShowsMixed(facts, w, r, b) ? new DisclosureDecision(true, DisclosureSource.Visual) : DisclosureDecision.No;
    }

    /// <summary>
    /// Whether a visual steps through <c>a</c> wholes and <c>b/c</c>, to one fraction (specs/070) or from one (specs/071), or finds
    /// them on its way, as 2 whole times and 2/3 for 8/3 (specs/075), also when it simplifies them, as 10/4 = 5/2 (PR 158 review).
    /// </summary>
    private static bool ShowsMixed(LessonFacts facts, int a, int b, int c) => facts.Visuals.Any(v =>
        v.Attributes.TryGetValue("a", out var va) && v.Attributes.TryGetValue("b", out var vb)
        && ((v.Type == QuestionForms.MixedFraction && v.Attributes.TryGetValue("c", out var vc) && (va, vb, vc) == (a, b, c))
            || (v.Type == QuestionForms.WholeByFraction && v.Attributes.TryGetValue("c", out var pieces) && WholeByFraction.Supports(va, vb, pieces) && va * pieces * c == MixedFraction.Answer(a, b, c).Numerator * vb)
            || (v.Type == QuestionForms.FractionMixed && (va, vb) == (MixedFraction.Answer(a, b, c).Numerator, c))));

    /// <summary>
    /// Every mixed number as one fraction, <c>2\frac{1}{4}</c> as <c>9/4</c>, before normalizing takes away the space or the
    /// command that parts the whole number from the fraction (PR 145 review). As the app reads it, <c>2 500/1000</c> is 2500 over 1000.
    /// </summary>
    private static string Improper(string source) => MixedNumber().Replace(source, match =>
    {
        int Part(string name) => int.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture);
        return string.Create(CultureInfo.InvariantCulture, $"{(Part("whole") * Part("bottom")) + Part("top")}/{Part("bottom")}");
    });

    [GeneratedRegex(@"(?<![0-9.,}])(?<whole>[0-9]{1,4})(?:\s*\\frac\s*\{\s*(?<top>[0-9]{1,4})\s*\}\s*\{\s*(?<bottom>[0-9]{1,4})\s*\}|(?:(?<=[0-9]{4})|(?! [0-9]{3}(?![0-9])))\s+(?<top>[0-9]{1,4})\s*/\s*(?<bottom>[0-9]{1,4}))", RegexOptions.CultureInvariant)]
    private static partial Regex MixedNumber();

    /// <summary>With one sign for each operation, and no brackets round a fraction: (2/3) · (4/5) is 2/3 · 4/5 (PR 142 review).</summary>
    private static string PlainFractions(LessonExpression e) => PlainFractions(e.Normalized);

    private static string PlainFractions(string normalized) => BracketedFraction().Replace(
        Adjacent().Replace(
            normalized.Replace("\\times", "·", StringComparison.Ordinal).Replace("\\div", "÷", StringComparison.Ordinal).Replace("\\left(", "(", StringComparison.Ordinal).Replace("\\right)", ")", StringComparison.Ordinal),
            "·"),
        "$1");

    /// <summary>Between two factors written without a sign, as in <c>(0,3)(0,6)</c> or <c>3(0,4)</c> (PR 146 review).</summary>
    [GeneratedRegex(@"(?<=\))(?=[(0-9]|\\frac)|(?<=[0-9])(?=\()", RegexOptions.CultureInvariant)]
    private static partial Regex Adjacent();

    /// <summary>
    /// Whether the text is <c>top/bottom</c>, as a whole number, as any equal fraction, or as an exact decimal with a point
    /// or a comma (PR 143 review). A rounded decimal is another number.
    /// </summary>
    private static bool IsNumber(string part, long top, long bottom)
    {
        if (FractionPattern().Match(part) is { Success: true } match)
        {
            return Number(match.Groups[1].Value) * bottom == top * (match.Groups[2].Success ? Number(match.Groups[2].Value) : 1);
        }

        return DecimalPattern().Match(part) is { Success: true } written
            && decimal.Parse($"{written.Groups[1].Value}.{written.Groups[2].Value}", CultureInfo.InvariantCulture) * bottom == top;
    }

    /// <summary>The two numbers of a fraction alone, whole or with decimals, as <c>3.0/5</c> or <c>\frac{3{,}0}{5}</c> (PR 188 review).</summary>
    private static (decimal Top, decimal Bottom)? FractionParts(string side)
    {
        static decimal Value(string number) => decimal.Parse(number.Replace("{,}", ".", StringComparison.Ordinal).Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        return FractionAlone().Match(side) is { Success: true } match ? (Value(match.Groups["top"].Value), Value(match.Groups["bottom"].Value)) : null;
    }

    [GeneratedRegex(@"^(?:\\frac\{(?<top>[0-9]{1,9}(?:(?:[.,]|\{,\})[0-9]{1,9})?)\}\{(?<bottom>[0-9]{1,9}(?:(?:[.,]|\{,\})[0-9]{1,9})?)\}|(?<top>[0-9]{1,9}(?:(?:[.,]|\{,\})[0-9]{1,9})?)/(?<bottom>[0-9]{1,9}(?:(?:[.,]|\{,\})[0-9]{1,9})?))$", RegexOptions.CultureInvariant)]
    private static partial Regex FractionAlone();

    /// <summary>A decimal, <c>1.125</c>, <c>1,125</c>, or as mathematics writes its comma, <c>1{,}125</c>.</summary>
    [GeneratedRegex(@"^([0-9]{1,9})(?:[.,]|\{,\})([0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalPattern();

    /// <summary>A fraction or a whole number in brackets of its own, as in <c>(2/3)·(4/5)</c> or <c>(2/5)(3)</c> (PR 156 review).</summary>
    [GeneratedRegex(@"\(([0-9]+(?:/[0-9]+)?)\)", RegexOptions.CultureInvariant)]
    private static partial Regex BracketedFraction();

    /// <summary>A whole number or a fraction alone, as the result of a calculation.</summary>
    [GeneratedRegex("^([0-9]{1,9})(?:/([0-9]{1,9}))?$", RegexOptions.CultureInvariant)]
    private static partial Regex FractionPattern();

    [GeneratedRegex("^([0-9]{1,9})x=([0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex ProductPattern();

    [GeneratedRegex(@"^([0-9]{1,9})x\+([0-9]{1,9})=([0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex TwoStepPattern();

    [GeneratedRegex(@"^([0-9]{1,9})x(?:\+([0-9]{1,9}))?=([0-9]{0,9})x\+([0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex BothSidesPattern();

    [GeneratedRegex(@"^(-?[0-9]{0,2})x(?:([+-])\(?(-?[0-9]{1,9})\)?)?=\(?(-?[0-9]{1,9})\)?$", RegexOptions.CultureInvariant)]
    private static partial Regex SignedEquationPattern();

    [GeneratedRegex(@"^\(?(-?[0-9]{1,9})\)?$", RegexOptions.CultureInvariant)]
    private static partial Regex SignedNumberPattern();

    [GeneratedRegex("^x=([0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex SolutionPattern();

    /// <summary>A lesson discloses when any translation does; an expression anywhere wins over a visual.</summary>
    public static DisclosureDecision For(IEnumerable<LessonFacts> translations, Instance instance)
    {
        var decisions = translations.Select(t => For(t, instance)).Where(d => d.Discloses).ToList();
        if (decisions.Count == 0)
        {
            return DisclosureDecision.No;
        }

        return decisions.Any(d => d.Where == DisclosureSource.Expression) ? new(true, DisclosureSource.Expression) : new(true, DisclosureSource.Visual);
    }
}
