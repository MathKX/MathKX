using System.Globalization;
using MathKX.Api.Dto;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Validators;

namespace MathKX.Api.Endpoints;

/// <summary>
/// Models for the visuals a lesson places with authored values (specs/003 contracts/api.md): the step-through
/// make-ten and groups from the same step models as practice, the ten-frame explorer's pairs, and the balance
/// explorer's states (specs/008), the sharing explorer's states (specs/010), the two-step explorer's states
/// (specs/011), the both-sides explorer's states (specs/012), the number line's places (specs/015), the fraction explorers (specs/016), and the percent explorers
/// (specs/017), the perimeter and area explorers and figures (specs/018), the square explorer, powers, roots, and
/// triangles (specs/019), the times explorer, equal groups, products, and quotients (specs/020), and products and
/// quotients with negative numbers (specs/021), and equations with negative numbers (specs/023). Lesson content,
/// not tied to an instance; the learner app requests them only once the lesson is shown.
/// </summary>
public static class VisualsEndpoints
{
    public const string Explorer = "ten-frame-explorer";
    public const string Balance = "balance-explorer";
    public const string Sharing = "balance-sharing-explorer";
    public const string TwoStep = "balance-two-step-explorer";
    public const string BothSides = "balance-both-sides-explorer";
    public const string NumberLine = "number-line-explorer";
    public const string Fraction = "fraction-explorer";
    public const string EqualFractions = "equal-fractions-explorer";
    public const string Percent = "percent-explorer";
    public const string PercentBar = "percent-bar-explorer";
    public const string PerimeterExplorer = "perimeter-explorer";
    public const string AreaExplorer = "area-explorer";
    public const string SquareExplorer = "square-explorer";
    public const string TimesExplorer = "times-explorer";

    public static IEndpointRouteBuilder MapVisuals(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/visuals/{type}", Visual);
        return app;
    }

    public static IResult Visual(string type, string? a, string? b, string? c, string? d, string? start, string? parts, string? coloured, string? whole, string? width, string? height, string? side, ContentCatalog catalog)
    {
        if (!catalog.VisualComponents.TryGetValue(type, out var component))
        {
            return Problems.NotFound("unknown-visual", $"{type} is not a registered visual component.");
        }

        if (type == Explorer)
        {
            return Results.Ok(new TenFrameExplorerDto(type, TenFrameExplorer.States().Select(s => new TenFrameExplorerStateDto(s.Filled, s.Partner)).ToList()));
        }

        if (type == Balance)
        {
            if (!int.TryParse(a, out var added) || !int.TryParse(b, out var total) || !InAttribute(component, "a", added) || !InAttribute(component, "b", total) || !BalanceExplorer.Supports(added, total))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show x + {a ?? "?"} = {b ?? "?"}: outside its attributes or without a whole-number solution of at least 1.");
            }

            var states = BalanceExplorer.States(added, total).Select(s => new BalanceStateDto(s.Left, s.Right, Tilt(s.Tilt), s.Solved)).ToList();
            return Results.Ok(new BalanceExplorerDto(type, added, total, states));
        }

        if (type == Sharing)
        {
            if (!int.TryParse(a, out var factor) || !int.TryParse(b, out var product) || !InAttribute(component, "a", factor) || !InAttribute(component, "b", product) || !SharingExplorer.Supports(factor, product))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"}x = {b ?? "?"}: outside its attributes or without a whole-number solution from 1 to 5.");
            }

            var shared = SharingExplorer.States(factor, product).Select(s => new SharingStateDto(s.Each, s.Loose, s.Kept, s.Solved)).ToList();
            return Results.Ok(new SharingExplorerDto(type, factor, product, shared));
        }

        if (type == TwoStep)
        {
            if (!int.TryParse(a, out var factor) || !int.TryParse(c, out var addend) || !int.TryParse(b, out var total)
                || !InAttribute(component, "a", factor) || !InAttribute(component, "c", addend) || !InAttribute(component, "b", total) || !TwoStepExplorer.Supports(factor, addend, total))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"}x + {c ?? "?"} = {b ?? "?"}: outside its attributes or without a whole-number solution from 1 to 5.");
            }

            var states = TwoStepExplorer.States(factor, addend, total).Select(s => new TwoStepStateDto(s.Left, s.Right, s.Each, s.Loose, s.Kept, s.Solved)).ToList();
            return Results.Ok(new TwoStepExplorerDto(type, factor, addend, total, states));
        }

        if (type == BothSides)
        {
            if (!int.TryParse(a, out var left) || !int.TryParse(c, out var addend) || !int.TryParse(d, out var right) || !int.TryParse(b, out var total)
                || !InAttribute(component, "a", left) || !InAttribute(component, "c", addend) || !InAttribute(component, "d", right) || !InAttribute(component, "b", total)
                || !BothSidesExplorer.Supports(left, addend, right, total))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"}x + {c ?? "?"} = {d ?? "?"}x + {b ?? "?"}: outside its attributes, without 2 or 3 boxes left once the boxes on the right are off, or without a whole-number solution from 1 to 5.");
            }

            var states = BothSidesExplorer.States(left, addend, right, total).Select(s => new BothSidesStateDto(s.LeftBoxes, s.RightBoxes, s.Left, s.Right, s.Each, s.Loose, s.Kept, s.Solved)).ToList();
            return Results.Ok(new BothSidesExplorerDto(type, left, addend, right, total, left - right, BothSidesExplorer.Sides(left, addend, right, total), states));
        }

        if (type == NumberLine)
        {
            if (!int.TryParse(start, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var from) || !InAttribute(component, "start", from) || !NumberLineExplorer.Supports(from))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot start at {start ?? "?"}: outside its attributes.");
            }

            var places = NumberLineExplorer.States(from).Select(s => new NumberLineStateDto(s.Position, s.Steps, s.Steps == 0 ? "none" : s.Left ? "left" : "right")).ToList();
            return Results.Ok(new NumberLineExplorerDto(type, from, places));
        }

        if (type == Fraction)
        {
            if (!int.TryParse(parts, out var count) || !InAttribute(component, "parts", count) || !FractionFigure.Supports(count))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {parts ?? "?"} parts: outside its attributes.");
            }

            return Results.Ok(new FractionExplorerDto(type, count, FractionFigure.MinParts, FractionFigure.MaxParts));
        }

        if (type == EqualFractions)
        {
            if (!int.TryParse(a, out var top) || !int.TryParse(b, out var bottom) || !InAttribute(component, "a", top) || !InAttribute(component, "b", bottom) || !EqualFractionsExplorer.Supports(top, bottom))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"}/{b ?? "?"}: outside its attributes or not between 0 and 1.");
            }

            var cuts = EqualFractionsExplorer.States(top, bottom).Select(s => new EqualFractionStateDto(s.Pieces, s.Numerator, s.Denominator)).ToList();
            return Results.Ok(new EqualFractionsExplorerDto(type, top, bottom, cuts));
        }

        if (type == Percent)
        {
            return int.TryParse(coloured, out var squares) && InAttribute(component, "coloured", squares)
                ? Results.Ok(new PercentExplorerDto(type, squares, PercentParts.Whole))
                : Problems.BadRequest("unsupported-values", $"{type} cannot show {coloured ?? "?"} squares: outside its attributes.");
        }

        if (type == PercentBar)
        {
            return int.TryParse(whole, out var number) && InAttribute(component, "whole", number) && PercentBarExplorer.Supports(number)
                ? Results.Ok(new PercentBarExplorerDto(type, number, PercentBarExplorer.States(number).Select(s => new PercentBarStateDto(s.Percent, s.Value)).ToList()))
                : Problems.BadRequest("unsupported-values", $"{type} cannot show percent of {whole ?? "?"}: outside its attributes or not ten whole parts of 2 to 20.");
        }

        // The times explorer is the area explorer's grid, read as rows of squares (specs/020 FR-007).
        if (type is PerimeterExplorer or AreaExplorer or TimesExplorer)
        {
            return int.TryParse(width, out var across) && int.TryParse(height, out var up) && InAttribute(component, "width", across) && InAttribute(component, "height", up) && RectangleExplorer.Supports(across, up)
                ? Results.Ok(new RectangleExplorerDto(type, across, up, RectangleExplorer.States().Select(s => new RectangleStateDto(s.Width, s.Height, s.Perimeter, s.Area)).ToList()))
                : Problems.BadRequest("unsupported-values", $"{type} cannot start at {width ?? "?"} by {height ?? "?"}: outside its attributes.");
        }

        if (type == SquareExplorer)
        {
            return int.TryParse(side, out var first) && InAttribute(component, "side", first) && Domain.Explanations.SquareExplorer.Supports(first)
                ? Results.Ok(new SquareExplorerDto(type, first, Domain.Explanations.SquareExplorer.States().Select(s => new SquareStateDto(s.Side, s.Square)).ToList()))
                : Problems.BadRequest("unsupported-values", $"{type} cannot start at a side of {side ?? "?"}: outside its attributes.");
        }

        if (component.Representation is null || !catalog.Representations.TryGetValue(component.Representation, out var representation))
        {
            return Problems.NotFound("unknown-visual", $"{type} has no step model.");
        }

        if (component.Form is QuestionForms.EqualFraction or QuestionForms.FractionSum or QuestionForms.FractionDifference or QuestionForms.FractionOf or QuestionForms.FractionPercent or QuestionForms.PercentOf
            or QuestionForms.SignedEquation or QuestionForms.PlusTimes or QuestionForms.MinusTimes or QuestionForms.BracketsTimes or QuestionForms.LengthUnit or QuestionForms.TimeUnit or QuestionForms.VolumeUnit or QuestionForms.MassUnit or QuestionForms.MissingAngle or QuestionForms.Mean or QuestionForms.CuboidVolume or QuestionForms.CuboidSurface or QuestionForms.TriangleArea or QuestionForms.ParallelogramArea or QuestionForms.TrapezoidArea or QuestionForms.MixedFraction or QuestionForms.FractionTimes or QuestionForms.FractionShare or QuestionForms.WholeByFraction or QuestionForms.CircleCircumference or QuestionForms.PyramidVolume or QuestionForms.AreaUnit or QuestionForms.LineZero or QuestionForms.SpeedUnit or QuestionForms.PolygonAngles or QuestionForms.ExpectedCount or QuestionForms.LongProduct or QuestionForms.SimilarTriangles or QuestionForms.TwoDigitQuotient or QuestionForms.DivisionRemainder or QuestionForms.TwoDigitProduct or QuestionForms.TwoDigitDifference or QuestionForms.TwoDigitSum or QuestionForms.TakeAway or QuestionForms.RepeatedGrowth or QuestionForms.GrowthFactor or QuestionForms.FactorOut or QuestionForms.ExpandBrackets or QuestionForms.LikeTerms or QuestionForms.StandardForm or QuestionForms.PowerRule or QuestionForms.Combinations or QuestionForms.SimpleInterest or QuestionForms.MapScale or QuestionForms.TravelSpeed or QuestionForms.TravelTime or QuestionForms.CylinderVolume or QuestionForms.CircleDiameter or QuestionForms.CircleArea or QuestionForms.Substitution or QuestionForms.UnitRate or QuestionForms.RatioShare or QuestionForms.Discount or QuestionForms.Markup or QuestionForms.Distance or QuestionForms.FindPercent or QuestionForms.Probability or QuestionForms.PercentWhole or QuestionForms.CutPercent or QuestionForms.RisePercent or QuestionForms.PerimeterSide or QuestionForms.AreaSide or QuestionForms.BoxHeight or QuestionForms.MeanMissing)
        {
            // None of these reads a fourth number, so one given is refused rather than ignored.
            return d is null
                ? FractionSteps(type, a, b, c, component, representation)
                : Problems.BadRequest("unsupported-values", $"{type} cannot show a fourth number, {d}.");
        }

        if (component.Form is QuestionForms.GridPerimeter or QuestionForms.SidePerimeter or QuestionForms.GridArea or QuestionForms.SideArea or QuestionForms.LArea or QuestionForms.LPerimeter
            or QuestionForms.SquareNumber or QuestionForms.Power or QuestionForms.SquareRoot or QuestionForms.Hypotenuse or QuestionForms.Leg
            or QuestionForms.GroupsOf or QuestionForms.Times or QuestionForms.Quotient or QuestionForms.UnlikeFractionSum or QuestionForms.UnlikeFractionDifference
            or QuestionForms.CommonFactor or QuestionForms.CommonMultiple or QuestionForms.Round or QuestionForms.PlaceValue or QuestionForms.Slope or QuestionForms.Intercept or QuestionForms.DataRange or QuestionForms.NumberSequence or QuestionForms.Median or QuestionForms.FractionProduct or QuestionForms.FractionQuotient or QuestionForms.EquationPair or QuestionForms.DecimalSum or QuestionForms.DecimalDifference or QuestionForms.DecimalProduct or QuestionForms.DecimalQuotient or QuestionForms.DecimalShift or QuestionForms.PlaceQuotient or QuestionForms.DecimalRound or QuestionForms.FractionDecimal or QuestionForms.DecimalFraction or QuestionForms.FractionMixed or QuestionForms.SimplifyFraction)
        {
            return ShapeSteps(type, a, b, c, d, component, representation);
        }

        if (!int.TryParse(a, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var va) || !int.TryParse(b, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var vb) || !Supported(component, representation, va, vb))
        {
            return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"} and {b ?? "?"}: outside its attributes or the {representation.Name} representation's supports.");
        }

        try
        {
            var steps = StepModels.ForValues(va, vb, representation.Name, StepKind.Explanation, form: component.Form);
            return Results.Ok(new VisualStepsDto(type, va, vb, steps.Select(StepDto.From).ToList()));
        }
        catch (UnsupportedStepsException error)
        {
            return Problems.NotFound("unknown-visual", error.Message);
        }
    }

    /// <summary>The steps for a fraction form (specs/016 FR-006), a part of a whole (specs/017 FR-007), or an equation with negative numbers (specs/023 FR-004), with <c>c</c> when the form has one; the step model refuses numbers that make no such question.</summary>
    private static IResult FractionSteps(string type, string? a, string? b, string? c, VisualComponentEntry component, RepresentationEntry representation)
    {
        int? third = int.TryParse(c, out var vc) ? vc : null;
        var thirdFits = component.Attributes.ContainsKey("c") ? third is int given && InAttribute(component, "c", given) : c is null;
        if (int.TryParse(a, out var va) && int.TryParse(b, out var vb) && thirdFits && InAttribute(component, "a", va) && InAttribute(component, "b", vb))
        {
            try
            {
                var steps = StepModels.ForValues(va, vb, representation.Name, StepKind.Explanation, third, form: component.Form);
                return Results.Ok(new VisualStepsDto(type, va, vb, steps.Select(StepDto.From).ToList(), third));
            }
            catch (UnsupportedStepsException)
            {
                // Reported below as any other unsupported values.
            }
        }

        return Problems.BadRequest("unsupported-values", $"{type} cannot show a = {a ?? "?"}, b = {b ?? "?"}{(c is null ? string.Empty : $", c = {c}")}: outside its attributes or not such a question.");
    }

    /// <summary>
    /// The steps for a rectangle, or for an L-shape with <c>c</c> and <c>d</c> (specs/018 FR-007), and for a power, a square
    /// root, or a triangle (specs/019 FR-007); the step model refuses a figure it does not draw.
    /// </summary>
    private static IResult ShapeSteps(string type, string? a, string? b, string? c, string? d, VisualComponentEntry component, RepresentationEntry representation)
    {
        var shaped = QuestionForms.IsLShape(component.Form!) || QuestionForms.IsUnlike(component.Form!) || component.Form == QuestionForms.Slope || component.Form == QuestionForms.Intercept || component.Form == QuestionForms.DataRange || component.Form == QuestionForms.NumberSequence || component.Form == QuestionForms.Median || component.Form == QuestionForms.FractionProduct || component.Form == QuestionForms.FractionQuotient || component.Form == QuestionForms.EquationPair;
        int? cut = int.TryParse(c, out var vc) ? vc : null;
        int? up = int.TryParse(d, out var vd) ? vd : null;
        var cutFits = shaped ? cut is int cw && up is int ch && InAttribute(component, "c", cw) && InAttribute(component, "d", ch) : c is null && d is null;
        if (int.TryParse(a, out var va) && int.TryParse(b, out var vb) && cutFits && InAttribute(component, "a", va) && InAttribute(component, "b", vb))
        {
            try
            {
                var steps = StepModels.ForValues(va, vb, representation.Name, StepKind.Explanation, cut, up, component.Form);
                return Results.Ok(new VisualStepsDto(type, va, vb, steps.Select(StepDto.From).ToList(), cut, up));
            }
            catch (UnsupportedStepsException)
            {
                // Reported below as any other unsupported values.
            }
        }

        return Problems.BadRequest("unsupported-values", $"{type} cannot show a = {a ?? "?"}, b = {b ?? "?"}{(c is null ? string.Empty : $", c = {c}")}{(d is null ? string.Empty : $", d = {d}")}: outside its attributes or not such a figure.");
    }

    private static string Tilt(BalanceTilt tilt) => tilt switch
    {
        BalanceTilt.LeftDown => "left-down",
        BalanceTilt.RightDown => "right-down",
        _ => "balanced",
    };

    private static bool InAttribute(VisualComponentEntry component, string name, int value) =>
        component.Attributes.TryGetValue(name, out var spec) && (spec.Min is null || value >= spec.Min) && (spec.Max is null || value <= spec.Max);

    /// <summary>The same check spec 001's validator makes for a <c>:::visual</c> with these values.</summary>
    private static bool Supported(VisualComponentEntry component, RepresentationEntry representation, int a, int b)
    {
        bool InSupport(string quantity, int value) =>
            !representation.Supports.TryGetValue(quantity, out var bounds) || (value >= bounds.Min && value <= bounds.Max);

        if (!InAttribute(component, "a", a) || !InAttribute(component, "b", b))
        {
            return false;
        }

        if (component.Form is QuestionForms.SignedProduct)
        {
            return SignedArithmetic.ProductSupports(a, b);
        }

        if (component.Form is QuestionForms.SignedQuotient)
        {
            return SignedArithmetic.QuotientSupports(a, b);
        }

        if (component.Form is QuestionForms.IntegerSum or QuestionForms.IntegerDifference)
        {
            return b != 0 && InSupport("start", a) && InSupport("change", b) && InSupport("end", component.Form == QuestionForms.IntegerSum ? a + b : a - b);
        }

        return InSupport("operand", a) && InSupport("operand", b) && InSupport("sum", a + b);
    }
}
