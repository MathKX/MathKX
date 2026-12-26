using System.Globalization;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Explanations;

public enum StepKind
{
    Help,
    Explanation,
}

public sealed record StepText(string Code, IReadOnlyDictionary<string, object> Values);

/// <summary>
/// One step of guided visual help or of a worked explanation. <see cref="Reveals"/> marks the step that shows
/// the total; only such a step may carry <c>sum</c> in its values or visual state.
/// </summary>
public sealed record StepModel(
    string Kind,
    string Representation,
    int Index,
    int Count,
    bool Reveals,
    IReadOnlyDictionary<string, object> Visual,
    StepText Text);

public sealed class UnsupportedStepsException(string representation, StepKind kind)
    : Exception($"{representation} has no {kind.ToString().ToLowerInvariant()} steps.")
{
    public string Representation { get; } = representation;

    public StepKind Kind { get; } = kind;
}

/// <summary>
/// Deterministic step models per representation (specs/002 research R15, contracts/api.md). The learner app
/// renders the delivered state and computes nothing mathematical; the service delivers one step at a time.
/// </summary>
public static class StepModels
{
    /// <summary>Every text code a step can carry; the learner app's dictionaries must have each one.</summary>
    public static readonly IReadOnlyList<string> TextCodes =
    [
        "explain.groups.show",
        "explain.groups.countFirst",
        "explain.groups.countSecond",
        "explain.groups.countAll",
        "explain.groups.twoGroups",
        "explain.groups.combine",
        "explain.groups.total",
        "explain.makeTen.frame",
        "explain.makeTen.need",
        "explain.makeTen.split",
        "explain.makeTen.total",
        "explain.balance.show",
        "explain.balance.takeAway",
        "explain.balance.solved",
        "explain.sharing.show",
        "explain.sharing.share",
        "explain.sharing.makeGroups",
        "explain.sharing.solved",
        "explain.twoStep.show",
        "explain.twoStep.takeAway",
        "explain.twoStep.share",
        "explain.twoStep.makeGroups",
        "explain.twoStep.solved",
        "explain.bothSides.show",
        "explain.bothSides.showOne",
        "explain.bothSides.takeBoxes",
        "explain.bothSides.takeBoxesOne",
        "explain.bothSides.takeAway",
        "explain.bothSides.share",
        "explain.bothSides.makeGroups",
        "explain.bothSides.solved",
        "explain.tenFrame.show",
        "explain.tenFrame.fill",
        "explain.tenFrame.solved",
        "explain.numberLine.show",
        "explain.numberLine.plus",
        "explain.numberLine.minus",
        "explain.numberLine.plusNegative",
        "explain.numberLine.minusNegative",
        "explain.numberLine.solvedSum",
        "explain.numberLine.solvedDifference",
        "explain.fractionBar.parts",
        "explain.fractionBar.coloured",
        "explain.fractionBar.solved",
        "explain.fractionLine.parts",
        "explain.fractionLine.point",
        "explain.fractionLine.solved",
        "explain.fractionCut.show",
        "explain.fractionCut.cut",
        "explain.fractionCut.join",
        "explain.fractionCut.solvedCut",
        "explain.fractionCut.solvedJoin",
        "explain.fractionParts.show",
        "explain.fractionParts.add",
        "explain.fractionParts.remove",
        "explain.fractionParts.solvedSum",
        "explain.fractionParts.solvedDifference",
        "explain.partBar.show",
        "explain.partBar.divide",
        "explain.partBar.one",
        "explain.partBar.solvedOne",
        "explain.partBar.solvedMany",
        "explain.hundredGrid.show",
        "explain.hundredGrid.rows",
        "explain.hundredGrid.rowsAndSquares",
        "explain.hundredGrid.squares",
        "explain.hundredGrid.solved",
        "explain.toPercent.show",
        "explain.toPercent.divide",
        "explain.toPercent.one",
        "explain.toPercent.solvedOne",
        "explain.toPercent.solvedMany",
        "explain.percentOf.show",
        "explain.percentOf.parts",
        "explain.percentOf.divide",
        "explain.percentOf.one",
        "explain.percentOf.solvedOne",
        "explain.percentOf.solvedMany",
        "explain.gridRectangle.around",
        "explain.gridRectangle.sides",
        "explain.gridRectangle.solvedPerimeter",
        "explain.gridRectangle.cover",
        "explain.gridRectangle.rows",
        "explain.gridRectangle.solvedArea",
        "explain.sideRectangle.show",
        "explain.sideRectangle.opposite",
        "explain.sideRectangle.solvedPerimeter",
        "explain.sideRectangle.squares",
        "explain.sideRectangle.solvedArea",
        "explain.lShape.showArea",
        "explain.lShape.split",
        "explain.lShape.parts",
        "explain.lShape.solvedArea",
        "explain.lShape.showPerimeter",
        "explain.lShape.sides",
        "explain.lShape.solvedPerimeter",
        "explain.gridSquare.show",
        "explain.gridSquare.rows",
        "explain.gridSquare.solvedSquare",
        "explain.gridSquare.root",
        "explain.gridSquare.count",
        "explain.gridSquare.solvedRoot",
        "explain.factors.show",
        "explain.factors.multiply",
        "explain.factors.solved",
        "explain.triangle.showHypotenuse",
        "explain.triangle.showLeg",
        "explain.triangle.squares",
        "explain.triangle.sum",
        "explain.triangle.difference",
        "explain.triangle.solvedHypotenuse",
        "explain.triangle.solvedLeg",
        "explain.equalGroups.show",
        "explain.equalGroups.count",
        "explain.equalGroups.solved",
        "explain.times.show",
        "explain.times.rows",
        "explain.times.solved",
        "explain.quotient.show",
        "explain.quotient.count",
        "explain.quotient.solved",
        "explain.signPattern.showFirst",
        "explain.signPattern.showSecond",
        "explain.signPattern.smaller",
        "explain.signPattern.larger",
        "explain.signPattern.solved",
        "explain.signRule.show",
        "explain.signRule.positive",
        "explain.signRule.negative",
        "explain.signRule.solved",
        "explain.inverseSteps.showSubtract",
        "explain.inverseSteps.showAdd",
        "explain.inverseSteps.showDivide",
        "explain.inverseSteps.subtracted",
        "explain.inverseSteps.added",
        "explain.inverseSteps.solvedSubtract",
        "explain.inverseSteps.solvedAdd",
        "explain.inverseSteps.solvedDivide",
        "explain.commonParts.show",
        "explain.commonParts.cut",
        "explain.commonParts.solvedSum",
        "explain.commonParts.solvedDifference",
        "explain.orderSteps.timesFirst",
        "explain.orderSteps.bracketsFirst",
        "explain.orderSteps.solvedPlus",
        "explain.orderSteps.solvedMinus",
        "explain.orderSteps.solvedTimes",
        "explain.commonLists.factorsOf",
        "explain.commonLists.factorsThen",
        "explain.commonLists.greatestFactor",
        "explain.commonLists.multiplesOf",
        "explain.commonLists.multiplesThen",
        "explain.commonLists.leastMultiple",
        "explain.placeTable.columns",
        "explain.placeTable.column",
        "explain.placeTable.worth",
        "explain.unitLadder.find",
        "explain.unitLadder.down",
        "explain.unitLadder.up",
        "explain.unitLadder.times",
        "explain.unitLadder.divided",
        "explain.angleFigure.line",
        "explain.angleFigure.triangle",
        "explain.angleFigure.point",
        "explain.angleFigure.sum",
        "explain.angleFigure.solved",
        "explain.meanBars.start",
        "explain.meanBars.sum",
        "explain.meanBars.solved",
        "explain.cuboid.start",
        "explain.cuboid.base",
        "explain.cuboid.oneLayer",
        "explain.cuboid.solved",
        "explain.surface.start",
        "explain.surface.top",
        "explain.surface.front",
        "explain.surface.side",
        "explain.surface.solved",
        "explain.triangle.start",
        "explain.triangle.rectangle",
        "explain.triangle.halves",
        "explain.triangle.solved",
        "explain.parallelogram.start",
        "explain.parallelogram.cut",
        "explain.parallelogram.moved",
        "explain.parallelogram.solved",
        "explain.trapezoid.start",
        "explain.trapezoid.copy",
        "explain.trapezoid.whole",
        "explain.trapezoid.solved",
        "explain.circumference.startDiameter",
        "explain.circumference.startRadius",
        "explain.circumference.diameter",
        "explain.circumference.unroll",
        "explain.circumference.solved",
        "explain.pyramid.base",
        "explain.pyramid.box",
        "explain.pyramid.solved",
        "explain.areaUnit.start",
        "explain.areaUnit.fill",
        "explain.areaUnit.times",
        "explain.areaUnit.divided",
        "explain.lineZero.start",
        "explain.lineZero.add",
        "explain.lineZero.take",
        "explain.lineZero.solved",
        "explain.speedUnit.hour",
        "explain.speedUnit.far",
        "explain.speedUnit.solvedKilometres",
        "explain.speedUnit.metres",
        "explain.speedUnit.solvedMetres",
        "explain.poly.split",
        "explain.poly.splitOne",
        "explain.poly.sum",
        "explain.poly.solvedSum",
        "explain.poly.solvedEach",
        "explain.poly.solvedLast",
        "explain.expect.share",
        "explain.expect.part",
        "explain.expect.solved",
        "explain.longProd.split",
        "explain.longProd.tens",
        "explain.longProd.ones",
        "explain.longProd.solved",
        "explain.similar.pair",
        "explain.similar.timesUp",
        "explain.similar.timesDown",
        "explain.similar.solvedUp",
        "explain.similar.solvedDown",
        "explain.twoQuot.split",
        "explain.twoQuot.tens",
        "explain.twoQuot.ones",
        "explain.twoQuot.solved",
        "explain.remainder.start",
        "explain.remainder.groups",
        "explain.remainder.solved",
        "explain.twoProd.tens",
        "explain.twoProd.ones",
        "explain.twoProd.solved",
        "explain.twoDiff.tens",
        "explain.twoDiff.solved",
        "explain.twoDiff.toTen",
        "explain.twoDiff.solvedFromTen",
        "explain.twoSum.tens",
        "explain.twoSum.ones",
        "explain.twoSum.solved",
        "explain.away.start",
        "explain.away.take",
        "explain.away.solved",
        "explain.away.toTen",
        "explain.away.rest",
        "explain.away.solvedFromTen",
        "explain.pair.startAdd",
        "explain.pair.startSubtract",
        "explain.pair.added",
        "explain.pair.subtracted",
        "explain.pair.solved",
        "explain.regrow.startUp",
        "explain.regrow.startDown",
        "explain.regrow.first",
        "explain.regrow.both",
        "explain.regrow.solved",
        "explain.growth.startUp",
        "explain.growth.startDown",
        "explain.growth.afterUp",
        "explain.growth.afterDown",
        "explain.growth.solved",
        "explain.factorOut.start",
        "explain.factorOut.lists",
        "explain.factorOut.solved",
        "explain.expandBrackets.start",
        "explain.expandBrackets.firstOne",
        "explain.expandBrackets.first",
        "explain.expandBrackets.solvedPlus",
        "explain.expandBrackets.solvedMinus",
        "explain.likeTerms.startPlus",
        "explain.likeTerms.startMinus",
        "explain.likeTerms.group",
        "explain.likeTerms.solvedPlus",
        "explain.likeTerms.pairs",
        "explain.likeTerms.solvedMinus",
        "explain.standardForm.writeStart",
        "explain.standardForm.writeTimes",
        "explain.standardForm.writeSolved",
        "explain.standardForm.findStart",
        "explain.standardForm.findTimes",
        "explain.standardForm.findSolved",
        "explain.standardForm.smallStart",
        "explain.standardForm.smallTimes",
        "explain.standardForm.smallSolved",
        "explain.powerRule.startTimes",
        "explain.powerRule.countTimes",
        "explain.powerRule.solvedTimes",
        "explain.powerRule.startOver",
        "explain.powerRule.crossOver",
        "explain.powerRule.solvedOver",
        "explain.combo.startTwo",
        "explain.combo.eachTwo",
        "explain.combo.solvedTwo",
        "explain.combo.startThree",
        "explain.combo.pairThree",
        "explain.combo.solvedThree",
        "explain.interest.startYears",
        "explain.interest.startMonths",
        "explain.interest.year",
        "explain.interest.years",
        "explain.interest.part",
        "explain.interest.parts",
        "explain.mapScale.startMap",
        "explain.mapScale.startPlan",
        "explain.mapScale.eachMap",
        "explain.mapScale.eachPlan",
        "explain.mapScale.realMap",
        "explain.mapScale.realPlan",
        "explain.mapScale.paperMap",
        "explain.mapScale.paperPlan",
        "explain.travelSpeed.start",
        "explain.travelSpeed.divide",
        "explain.travelSpeed.whole",
        "explain.travelSpeed.halves",
        "explain.travelSpeed.half",
        "explain.travelTime.start",
        "explain.travelTime.hour",
        "explain.travelTime.whole",
        "explain.travelTime.half",
        "explain.cylinder.startDiameter",
        "explain.cylinder.startRadius",
        "explain.cylinder.radius",
        "explain.cylinder.bottom",
        "explain.cylinder.solved",
        "explain.circleMeasure.start",
        "explain.circleMeasure.times",
        "explain.circleMeasure.solved",
        "explain.circleMeasure.diameter",
        "explain.circleMeasure.radius",
        "explain.circleArea.startDiameter",
        "explain.circleArea.startRadius",
        "explain.circleArea.radius",
        "explain.circleArea.sectors",
        "explain.circleArea.solved",
        "explain.substitution.swap",
        "explain.substitution.times",
        "explain.substitution.solved",
        "explain.rate.start",
        "explain.rate.one",
        "explain.rate.solved",
        "explain.ratio.start",
        "explain.ratio.part",
        "explain.ratio.solved",
        "explain.ratio.single",
        "explain.discount.start",
        "explain.discount.cut",
        "explain.discount.solved",
        "explain.discount.half",
        "explain.markup.start",
        "explain.markup.rise",
        "explain.markup.solved",
        "explain.distance.start",
        "explain.distance.each",
        "explain.distance.solved",
        "explain.slope.start",
        "explain.slope.up",
        "explain.slope.down",
        "explain.slope.solved",
        "explain.intercept.start",
        "explain.intercept.up",
        "explain.intercept.down",
        "explain.intercept.solved",
        "explain.range.start",
        "explain.range.ends",
        "explain.range.solved",
        "explain.sequence.changeRising",
        "explain.sequence.changeFalling",
        "explain.sequence.steps",
        "explain.sequence.solvedRising",
        "explain.sequence.solvedFalling",
        "explain.median.start",
        "explain.median.middle",
        "explain.median.solved",
        "explain.findPercent.start",
        "explain.findPercent.simplify",
        "explain.findPercent.parts",
        "explain.findPercent.solved",
        "explain.findPercent.solvedOne",
        "explain.probability.start",
        "explain.probability.total",
        "explain.probability.solved",
        "explain.probability.solvedLowest",
        "explain.fractionProduct.columns",
        "explain.fractionProduct.rows",
        "explain.fractionProduct.solved",
        "explain.fractionProduct.solvedLowest",
        "explain.fractionQuotient.show",
        "explain.fractionQuotient.cut",
        "explain.fractionQuotient.same",
        "explain.fractionQuotient.solved",
        "explain.fractionQuotient.solvedLowest",
        "explain.decimalColumns.line",
        "explain.decimalColumns.fill",
        "explain.decimalColumns.same",
        "explain.decimalColumns.solved",
        "explain.decimalColumns.solvedCarry",
        "explain.decimalColumns.solvedShort",
        "explain.decimalColumns.solvedCarryShort",
        "explain.decimalDifference.solved",
        "explain.decimalDifference.solvedExchange",
        "explain.decimalDifference.solvedShort",
        "explain.decimalDifference.solvedExchangeShort",
        "explain.decimalProduct.sides",
        "explain.decimalProduct.sidesWhole",
        "explain.decimalProduct.cut",
        "explain.decimalProduct.cutWhole",
        "explain.decimalProduct.solved",
        "explain.decimalProduct.solvedShort",
        "explain.decimalProduct.solvedWhole",
        "explain.decimalProduct.solvedWholeShort",
        "explain.decimalQuotient.start",
        "explain.decimalQuotient.startWhole",
        "explain.decimalQuotient.cut",
        "explain.decimalQuotient.cutWhole",
        "explain.decimalQuotient.solved",
        "explain.decimalQuotient.solvedWhole",
        "explain.decimalShift.start",
        "explain.decimalShift.moveOne",
        "explain.decimalShift.moveTwo",
        "explain.decimalShift.solved",
        "explain.decimalShift.solvedWhole",
        "explain.decimalShift.solvedZero",
        "explain.placeQuotient.start",
        "explain.placeQuotient.moveOne",
        "explain.placeQuotient.moveTwo",
        "explain.placeQuotient.solved",
        "explain.placeQuotient.solvedOnes",
        "explain.placeQuotient.solvedTenths",
        "explain.fractionDecimal.start",
        "explain.fractionDecimal.startMore",
        "explain.fractionDecimal.cutTenths",
        "explain.fractionDecimal.cutHundredths",
        "explain.fractionDecimal.cutReady",
        "explain.fractionDecimal.solvedTenths",
        "explain.fractionDecimal.solvedReady",
        "explain.fractionDecimal.solvedHundredths",
        "explain.fractionDecimal.solvedHundredthsShort",
        "explain.decimalFraction.start",
        "explain.decimalFraction.startMore",
        "explain.decimalFraction.cutTenths",
        "explain.decimalFraction.cutHundredths",
        "explain.decimalFraction.solvedTenths",
        "explain.decimalFraction.solvedTenthsLowest",
        "explain.decimalFraction.solvedHundredths",
        "explain.decimalFraction.solvedHundredthsLowest",
        "explain.mixedFraction.start",
        "explain.mixedFraction.cut",
        "explain.mixedFraction.solved",
        "explain.fractionMixed.start",
        "explain.fractionMixed.wholes",
        "explain.fractionMixed.solved",
        "explain.simplify.start",
        "explain.simplify.group",
        "explain.simplify.solved",
        "explain.fractionTimes.start",
        "explain.fractionTimes.count",
        "explain.fractionTimes.solved",
        "explain.fractionTimes.solvedLowest",
        "explain.fractionShare.start",
        "explain.fractionShare.share",
        "explain.fractionShare.cut",
        "explain.fractionShare.solvedShared",
        "explain.fractionShare.solved",
        "explain.fractionShare.solvedLowest",
        "explain.wholeByFraction.start",
        "explain.wholeByFraction.each",
        "explain.wholeByFraction.cut",
        "explain.wholeByFraction.solvedUnit",
        "explain.wholeByFraction.solvedWhole",
        "explain.wholeByFraction.solved",
        "explain.wholeByFraction.solvedLowest",
        "explain.percentWhole.start",
        "explain.percentWhole.parts",
        "explain.percentWhole.partsOne",
        "explain.percentWhole.solved",
        "explain.cutPercent.start",
        "explain.cutPercent.simplify",
        "explain.cutPercent.parts",
        "explain.cutPercent.solved",
        "explain.cutPercent.solvedOne",
        "explain.risePercent.start",
        "explain.risePercent.simplify",
        "explain.risePercent.parts",
        "explain.risePercent.solved",
        "explain.risePercent.solvedOne",
        "explain.side.start",
        "explain.side.half",
        "explain.side.solved",
        "explain.height.start",
        "explain.height.base",
        "explain.height.solved",
        "explain.missing.start",
        "explain.missing.total",
        "explain.missing.solved",
        "explain.width.start",
        "explain.width.row",
        "explain.width.solved",
        "explain.timeLadder.find",
        "explain.timeLadder.down",
        "explain.timeLadder.up",
        "explain.timeLadder.times",
        "explain.timeLadder.divided",
        "explain.roundingLine.between",
        "explain.roundingLine.half",
        "explain.roundingLine.down",
        "explain.roundingLine.up",
        "explain.roundingLine.halfUp",
    ];

    /// <summary>The representations that read a third number without a fourth: one of them alone would explain another question.</summary>
    private static readonly HashSet<string> ReadThird = new(StringComparer.Ordinal) { "balance-two-step", "fraction-cut", "fraction-parts", "part-bar", "inverse-steps", "order-steps", "place-table", "unit-ladder", "time-ladder", "volume-ladder", "mass-ladder", "angle-figure", "mean-bars", "cuboid-layers", "cuboid-faces", "rate-table", "ratio-bar", "box-height-layers", "mean-missing-bars", "trapezoid-double", "substitute-steps", "mixed-bars", "repeated-bars", "shared-grid", "fit-bar", "cylinder-base", "scale-ruler", "interest-bar", "growth-years", "area-grid", "pyramid-box", "draws-bar", "similar-pair", "choice-grid", "factor-rows", "tens-ladder", "x-tiles", "bracket-box" };

    public static bool TryParseKind(string? text, out StepKind kind)
    {
        switch (text)
        {
            case "help":
                kind = StepKind.Help;
                return true;
            case "explanation":
                kind = StepKind.Explanation;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    /// <summary>The representation the instance lists first for the kind, or null when it lists none.</summary>
    public static string? RepresentationFor(Instance instance, StepKind kind)
    {
        var list = kind == StepKind.Help ? instance.Representations.Help : instance.Representations.Explanation;
        return list.Count > 0 ? list[0] : null;
    }

    public static IReadOnlyList<StepModel> For(Instance instance, string representation, StepKind kind)
    {
        var offered = kind == StepKind.Help ? instance.Representations.Help : instance.Representations.Explanation;
        if (!offered.Contains(representation, StringComparer.Ordinal))
        {
            throw new UnsupportedStepsException(representation, kind);
        }

        return ForValues(instance.A, instance.B, representation, kind, instance.C, instance.D, instance.Form);
    }

    /// <summary>
    /// The steps for a question's numbers: the single source for a question's help and explanation and for a lesson's
    /// visual with authored values (specs/003 FR-008), so the two can never disagree. <paramref name="c"/> is the third
    /// number of a two-step or both-sides equation (specs/011), and <paramref name="d"/> the boxes on the right of a
    /// both-sides equation (specs/012). <paramref name="form"/> matters only to a representation that serves more than one
    /// form: the number line needs to know whether to add or subtract (specs/015).
    /// </summary>
    public static IReadOnlyList<StepModel> ForValues(int a, int b, string representation, StepKind kind, int? c = null, int? d = null, string? form = null)
    {
        // Only some representations read c alone, and only the both-sides balance reads d; another representation would
        // explain another equation (PR 65 review, specs/012).
        if ((c is not null && d is null && !ReadThird.Contains(representation)) || (d is not null && representation is not ("balance-both-sides" or "grid-l-shape" or "common-parts" or "product-grid" or "quotient-bars" or "slope-grid" or "intercept-grid" or "range-line" or "sequence-steps" or "median-line" or "equation-columns")))
        {
            throw new UnsupportedStepsException(representation, kind);
        }

        var steps = (representation, kind) switch
        {
            ("groups", StepKind.Help) => GroupsHelp(a, b),
            ("groups", StepKind.Explanation) => GroupsExplanation(a, b),
            ("make-ten", _) => MakeTen(a, b),
            ("balance", _) => Balance(a, b),
            ("balance-sharing", _) => Sharing(a, b),
            ("balance-two-step", _) when c is int added => TwoStep(a, added, b),
            ("balance-both-sides", _) when c is int added && d is int right => BothSides(a, added, right, b),
            // The frame holds ten, so it draws only a + ? = 10 with a part from 0 to 10 (specs/014).
            ("ten-frame", _) when b == MissingPartGenerator.Ten && a >= 0 && a <= b => TenFrame(a, b),
            ("number-line", _) when form == QuestionForms.IntegerSum && OnLine(a, b, a + b) => NumberLine(a, b, a + b, difference: false),
            ("number-line", _) when form == QuestionForms.IntegerDifference && OnLine(a, b, a - b) => NumberLine(a, b, a - b, difference: true),
            ("fraction-bar", _) when Proper(a, b) => FractionBar(a, b),
            ("fraction-line", _) when Proper(a, b) => FractionLine(a, b),
            ("fraction-cut", _) when c is int parts && Proper(a, b) && FractionFigure.Supports(parts) && b != parts && (b % parts == 0 || parts % b == 0) && a * parts % b == 0 => FractionCut(a, b, parts),
            ("fraction-parts", _) when form == QuestionForms.FractionSum && c is int parts && FractionFigure.Supports(parts) && a >= 1 && b >= 1 && a <= parts - b => FractionParts(a, b, parts, difference: false),
            ("fraction-parts", _) when form == QuestionForms.FractionDifference && c is int parts && FractionFigure.Supports(parts) && b >= 1 && a > b && a <= parts => FractionParts(a, b, parts, difference: true),
            ("part-bar", _) when c is int whole && Proper(a, b) && PartSize.Supports(whole, b) => PartBar(a, b, whole),
            ("hundred-grid", _) when b == PercentParts.Whole && a >= 1 && a < b => HundredGrid(a),
            ("percent-bar", _) when form == QuestionForms.FractionPercent && Proper(a, b) && PercentParts.Supports(b) => ToPercent(a, b),
            ("percent-bar", _) when form == QuestionForms.PercentOf && PercentOfSupports(a, b) => PercentOf(a, b),
            ("grid-rectangle", _) when c is null && form == QuestionForms.GridPerimeter && RectangleFigure.OnGrid(a, b) => GridPerimeter(a, b),
            ("grid-rectangle", _) when c is null && form == QuestionForms.GridArea && RectangleFigure.OnGrid(a, b) => GridArea(a, b),
            ("side-rectangle", _) when c is null && form == QuestionForms.SidePerimeter && RectangleFigure.WithSides(a, b) => SidePerimeter(a, b),
            ("side-rectangle", _) when c is null && form == QuestionForms.SideArea && RectangleFigure.WithSides(a, b) => SideArea(a, b),
            ("grid-l-shape", _) when form == QuestionForms.LArea && c is int cw && d is int ch && LShapeFigure.Supports(a, b, cw, ch) => LArea(a, b, cw, ch),
            ("grid-l-shape", _) when form == QuestionForms.LPerimeter && c is int cw && d is int ch && LShapeFigure.Supports(a, b, cw, ch) => LPerimeter(a, b, cw, ch),
            ("grid-square", _) when c is null && form == QuestionForms.SquareNumber && PowerFigure.SquareSupports(a, b) => GridSquare(a),
            ("grid-square", _) when c is null && form == QuestionForms.SquareRoot && PowerFigure.RootSupports(a, b) => GridRoot(a, PowerFigure.Root(a)!.Value),
            ("repeated-factors", _) when c is null && form == QuestionForms.Power && PowerFigure.PowerSupports(a, b) => Factors(a, b),
            ("right-triangle", _) when c is null && form == QuestionForms.Hypotenuse && RightTriangle.Hypotenuse(a, b) is int hypotenuse => TriangleHypotenuse(a, b, hypotenuse),
            ("right-triangle", _) when c is null && form == QuestionForms.Leg && RightTriangle.Leg(a, b) is int leg => TriangleLeg(a, b, leg),
            ("equal-groups", _) when c is null && form == QuestionForms.GroupsOf && Multiplication.GroupsSupports(a, b) => EqualGroups(a, b),
            ("times-array", _) when c is null && form == QuestionForms.Times && Multiplication.TimesSupports(a, b) => TimesArray(a, b),
            ("division-array", _) when c is null && form == QuestionForms.Quotient && Multiplication.QuotientSupports(a, b) => DivisionArray(a, b),
            ("sign-pattern", _) when c is null && form == QuestionForms.SignedProduct && SignedArithmetic.ProductSupports(a, b) => SignPattern(a, b),
            ("sign-rule", _) when c is null && form == QuestionForms.SignedQuotient && SignedArithmetic.QuotientSupports(a, b) => SignRule(a, b),
            ("inverse-steps", _) when form == QuestionForms.SignedEquation && c is int added && SignedEquation.Supports(a, added, b) => InverseSteps(a, added, b),
            ("time-ladder", _) when form == QuestionForms.TimeUnit && c is int timeUnit && TimeUnits.Supports(a, b, timeUnit) => TimeLadder(a, b, timeUnit),
            ("unit-ladder", _) when form == QuestionForms.LengthUnit && c is int unit && LengthUnits.Supports(a, b, unit) => UnitLadder(a, b, unit, LengthUnits.Ladder, LengthUnits.Symbol),
            ("cuboid-layers", _) when form == QuestionForms.CuboidVolume && c is int high && Cuboid.Supports(a, b, high) => CuboidLayers(a, b, high),
            ("cuboid-faces", _) when form == QuestionForms.CuboidSurface && c is int tall && CuboidSurface.Supports(a, b, tall) => CuboidFaces(a, b, tall),
            ("box-height-layers", _) when form == QuestionForms.BoxHeight && c is int wide && BoxHeight.Supports(a, b, wide) => BoxHeightLayers(a, b, wide),
            ("mean-missing-bars", _) when form == QuestionForms.MeanMissing && c is int other && MeanMissing.Supports(a, b, other) => MeanMissingBars(a, b, other),
            ("area-side-grid", _) when form == QuestionForms.AreaSide && AreaSide.Supports(a, b) => AreaSideGrid(a, b),
            ("perimeter-side-figure", _) when form == QuestionForms.PerimeterSide && PerimeterSide.Supports(a, b) => PerimeterSideFigure(a, b),
            ("discount-bar", _) when form == QuestionForms.Discount && Discount.Supports(a, b) => DiscountBar(a, b),
            ("markup-bar", _) when form == QuestionForms.Markup && Markup.Supports(a, b) => MarkupBar(a, b),
            ("distance-bar", _) when form == QuestionForms.Distance && Distance.Supports(a, b) => DistanceBar(a, b),
            ("slope-grid", _) when form == QuestionForms.Slope && c is int sc && d is int sd && Slope.Supports(a, b, sc, sd) => SlopeGrid(a, b, sc, sd),
            ("intercept-grid", _) when form == QuestionForms.Intercept && c is int sc && d is int sd && Intercept.Supports(a, b, sc, sd) => InterceptGrid(a, b, sc, sd),
            ("range-line", _) when form == QuestionForms.DataRange && c is int sc && d is int sd && DataRange.Supports(a, b, sc, sd) => RangeLine(a, b, sc, sd),
            ("sequence-steps", _) when form == QuestionForms.NumberSequence && c is int sc && d is int sd && NumberSequence.Supports(a, b, sc, sd) => SequenceSteps(a, b, sc, sd),
            ("median-line", _) when form == QuestionForms.Median && c is int sc && d is int sd && Median.Supports(a, b, sc, sd) => MedianLine(a, b, sc, sd),
            ("find-percent-bar", _) when form == QuestionForms.FindPercent && FindPercent.Supports(a, b) => FindPercentBar(a, b),
            ("quotient-bars", _) when form == QuestionForms.FractionQuotient && c is int top && d is int bottom && FractionQuotient.Supports(a, b, top, bottom) => QuotientBars(a, b, top, bottom),
            ("decimal-columns", _) when form == QuestionForms.DecimalSum && DecimalSum.Supports(a, b) => DecimalColumns(a, b, difference: false),
            ("decimal-columns", _) when form == QuestionForms.DecimalDifference && DecimalDifference.Supports(a, b) => DecimalColumns(a, b, difference: true),
            ("decimal-area", _) when form == QuestionForms.DecimalProduct && DecimalProduct.Supports(a, b) => DecimalArea(a, b),
            ("decimal-bar", _) when form == QuestionForms.DecimalQuotient && DecimalQuotient.Supports(a, b) => DecimalBar(a, b),
            ("place-shift", _) when form == QuestionForms.DecimalShift && DecimalShift.Supports(a, b) => PlaceShift(a, b),
            ("place-shift-right", _) when form == QuestionForms.PlaceQuotient && PlaceQuotient.Supports(a, b) => PlaceShiftRight(a, b),
            ("rounding-line-decimal", _) when form == QuestionForms.DecimalRound && DecimalRounding.Supports(a, b) => DecimalRoundingLine(a, b),
            ("decimal-square", _) when form == QuestionForms.FractionDecimal && FractionDecimal.Supports(a, b) => DecimalSquare(a, b),
            ("place-square", _) when form == QuestionForms.DecimalFraction && DecimalFraction.Supports(a, b) => PlaceSquare(a, b),
            ("mixed-bars", _) when form == QuestionForms.MixedFraction && c is int cuts && MixedFraction.Supports(a, b, cuts) => MixedBars(a, b, cuts),
            ("whole-bars", _) when form == QuestionForms.FractionMixed && FractionMixed.Supports(a, b) => WholeBars(a, b),
            ("joined-bar", _) when form == QuestionForms.SimplifyFraction && SimplifyFraction.Supports(a, b) => JoinedBar(a, b),
            ("repeated-bars", _) when form == QuestionForms.FractionTimes && c is int cells && FractionTimes.Supports(a, b, cells) => RepeatedBars(a, b, cells),
            ("shared-grid", _) when form == QuestionForms.FractionShare && c is int among && FractionShare.Supports(a, b, among) => SharedGrid(a, b, among),
            ("fit-bar", _) when form == QuestionForms.WholeByFraction && c is int pieces && WholeByFraction.Supports(a, b, pieces) => FitBar(a, b, pieces),
            ("product-grid", _) when form == QuestionForms.FractionProduct && c is int top && d is int bottom && FractionProduct.Supports(a, b, top, bottom) => ProductGrid(a, b, top, bottom),
            ("probability-balls", _) when form == QuestionForms.Probability && Probability.Supports(a, b) => ProbabilityBalls(a, b),
            ("percent-whole-bar", _) when form == QuestionForms.PercentWhole && PercentWhole.Supports(a, b) => PercentWholeBar(a, b),
            ("cut-percent-bar", _) when form == QuestionForms.CutPercent && CutPercent.Supports(a, b) => CutPercentBar(a, b),
            ("rise-percent-bar", _) when form == QuestionForms.RisePercent && RisePercent.Supports(a, b) => RisePercentBar(a, b),
            ("ratio-bar", _) when form == QuestionForms.RatioShare && c is int whole && RatioShare.Supports(a, b, whole) => RatioBar(a, b, whole),
            ("rate-table", _) when form == QuestionForms.UnitRate && c is int asked && UnitRate.Supports(a, b, asked) => RateTable(a, b, asked),
            ("triangle-half", _) when form == QuestionForms.TriangleArea && TriangleArea.Supports(a, b) => TriangleHalf(a, b),
            ("parallelogram-move", _) when form == QuestionForms.ParallelogramArea && ParallelogramArea.Supports(a, b) => ParallelogramMove(a, b),
            ("circle-sectors", _) when form == QuestionForms.CircleArea && CircleArea.Supports(a, b) => CircleSectors(a, b),
            ("circle-measure", _) when form == QuestionForms.CircleDiameter && CircleMeasure.Supports(a, b) => CircleMeasured(a, b),
            ("cylinder-base", _) when form == QuestionForms.CylinderVolume && c is int given && Cylinder.Supports(a, b, given) => CylinderFilled(a, b, given),
            ("road-hours", _) when form == QuestionForms.TravelTime && TravelTime.Supports(a, b) => RoadHours(a, b),
            ("road-speed", _) when form == QuestionForms.TravelSpeed && TravelSpeed.Supports(a, b) => RoadSpeed(a, b),
            ("scale-ruler", _) when form == QuestionForms.MapScale && c is int wanted && MapScale.Supports(a, b, wanted) => ScaleRuler(a, b, wanted),
            ("interest-bar", _) when form == QuestionForms.SimpleInterest && c is int time && SimpleInterest.Supports(a, b, time) => InterestBar(a, b, time),
            ("choice-grid", _) when form == QuestionForms.Combinations && c is int third && Combinations.Supports(a, b, third) => ChoiceGrid(a, b, third),
            ("factor-rows", _) when form == QuestionForms.PowerRule && c is int second && PowerRule.Supports(a, b, second) => FactorRows(a, b, second),
            ("tens-ladder", _) when form == QuestionForms.StandardForm && c is int sought && StandardForm.Supports(a, b, sought) => TensLadder(a, b, sought),
            ("x-tiles", _) when form == QuestionForms.LikeTerms && c is int last && LikeTerms.Supports(a, b, last) => XTiles(a, b, last),
            ("bracket-box", _) when form == QuestionForms.ExpandBrackets && c is int inside && ExpandBrackets.Supports(a, b, inside) => BracketBox(a, b, inside),
            ("factor-box", _) when form == QuestionForms.FactorOut && FactorOut.Supports(a, b) => FactorBox(a, b),
            ("growth-bar", _) when form == QuestionForms.GrowthFactor && GrowthFactor.Supports(a, b) => GrowthBar(a, b),
            ("growth-years", _) when form == QuestionForms.RepeatedGrowth && c is int count && RepeatedGrowth.Supports(a, b, count) => GrowthYears(a, b, count),
            ("equation-columns", _) when form == QuestionForms.EquationPair && c is int total && d is int under && EquationPair.Supports(a, b, total, under) => EquationColumns(a, b, total, under),
            ("counters-crossed", _) when form == QuestionForms.TakeAway && TakeAway.Supports(a, b) => CountersCrossed(a, b),
            ("tens-and-ones", _) when form == QuestionForms.TwoDigitSum && TwoDigitSum.Supports(a, b) => TensAndOnes(a, b),
            ("jumps-back", _) when form == QuestionForms.TwoDigitDifference && TwoDigitDifference.Supports(a, b) => JumpsBack(a, b),
            ("split-rectangle", _) when form == QuestionForms.TwoDigitProduct && TwoDigitProduct.Supports(a, b) => SplitRectangle(a, b),
            ("remainder-bar", _) when form == QuestionForms.DivisionRemainder && DivisionRemainder.Supports(a, b) => RemainderBar(a, b),
            ("split-quotient", _) when form == QuestionForms.TwoDigitQuotient && TwoDigitQuotient.Supports(a, b) => SplitQuotient(a, b),
            ("similar-pair", _) when form == QuestionForms.SimilarTriangles && c is int match && SimilarTriangles.Supports(a, b, match) => SimilarPair(a, b, match),
            ("four-parts", _) when form == QuestionForms.LongProduct && LongProduct.Supports(a, b) => FourParts(a, b),
            ("draws-bar", _) when form == QuestionForms.ExpectedCount && c is int draws && ExpectedCount.Supports(a, b, draws) => DrawsBar(a, b, draws),
            ("polygon-fan", _) when form == QuestionForms.PolygonAngles && PolygonAngles.Supports(a, b) => PolygonFan(a, b),
            ("speed-table", _) when form == QuestionForms.SpeedUnit && SpeedUnit.Supports(a, b) => SpeedTable(a, b),
            ("line-axes", _) when form == QuestionForms.LineZero && LineZero.Supports(a, b) => LineAxes(a, b),
            ("area-grid", _) when form == QuestionForms.AreaUnit && c is int areaUnit && AreaUnits.Supports(a, b, areaUnit) => AreaGrid(a, b, areaUnit),
            ("pyramid-box", _) when form == QuestionForms.PyramidVolume && c is int apex && Pyramid.Supports(a, b, apex) => PyramidBox(a, b, apex),
            ("circle-unroll", _) when form == QuestionForms.CircleCircumference && CircleCircumference.Supports(a, b) => CircleUnroll(a, b),
            ("trapezoid-double", _) when form == QuestionForms.TrapezoidArea && c is int high && TrapezoidArea.Supports(a, b, high) => TrapezoidDouble(a, b, high),
            ("substitute-steps", _) when form == QuestionForms.Substitution && c is int high && Substitution.Supports(a, b, high) => SubstituteSteps(a, b, high),
            ("mean-bars", _) when form == QuestionForms.Mean && c is int third && Mean.Supports(a, b, third) => MeanBars(a, b, third),
            ("angle-figure", _) when form == QuestionForms.MissingAngle && c is int figure && Angles.Supports(a, b, figure) => AngleFigure(a, b, figure),
            ("mass-ladder", _) when form == QuestionForms.MassUnit && c is int massUnit && MassUnits.Supports(a, b, massUnit) => UnitLadder(a, b, massUnit, MassUnits.Ladder, MassUnits.Symbol),
            ("volume-ladder", _) when form == QuestionForms.VolumeUnit && c is int volumeUnit && VolumeUnits.Supports(a, b, volumeUnit) => UnitLadder(a, b, volumeUnit, VolumeUnits.Ladder, VolumeUnits.Symbol),
            ("place-table", _) when form == QuestionForms.PlaceValue && PlaceValue.Supports(a, b) && (c is null || c == PlaceValue.Digit(a, b)) => PlaceTable(a, b),
            ("rounding-line", _) when c is null && form == QuestionForms.Round && Rounding.Supports(a, b) => RoundingLine(a, b),
            ("common-lists", _) when c is null && form is not null && CommonFactors.Supports(form, a, b) => CommonLists(form, a, b),
            ("order-steps", _) when form is not null && c is int third && OrderOfOperations.Supports(form, a, b, third) => OrderSteps(form, a, b, third),
            ("common-parts", _) when form is not null && QuestionForms.IsUnlike(form) && c is int top && d is int bottom && UnlikeFractions.Supports(a, b, top, bottom, form == QuestionForms.UnlikeFractionDifference)
                => CommonParts(a, b, top, bottom, form == QuestionForms.UnlikeFractionDifference),
            _ => throw new UnsupportedStepsException(representation, kind),
        };

        var kindName = kind == StepKind.Help ? "help" : "explanation";
        return steps.Select((s, i) => new StepModel(kindName, representation, i, steps.Count, s.Reveals, s.Visual, s.Text)).ToList();
    }

    private sealed record Raw(bool Reveals, IReadOnlyDictionary<string, object> Visual, StepText Text);

    /// <summary>
    /// The order of operations (specs/024 FR-003): first the part worked first, the product <c>b · c</c> or the sum in
    /// brackets, as <c>first</c>; then the last operation, with the answer <c>x</c>, on the last step only.
    /// </summary>
    private static List<Raw> OrderSteps(string form, int a, int b, int c)
    {
        var first = OrderOfOperations.First(form, a, b, c);
        var x = OrderOfOperations.Answer(form, a, b, c);
        var brackets = form == QuestionForms.BracketsTimes;
        var opening = brackets
            ? new StepText("explain.orderSteps.bracketsFirst", V(("a", a), ("b", b), ("p", first)))
            : new StepText("explain.orderSteps.timesFirst", V(("b", b), ("c", c), ("p", first)));
        var closing = form switch
        {
            QuestionForms.PlusTimes => new StepText("explain.orderSteps.solvedPlus", V(("a", a), ("p", first), ("x", x))),
            QuestionForms.MinusTimes => new StepText("explain.orderSteps.solvedMinus", V(("a", a), ("p", first), ("x", x))),
            _ => new StepText("explain.orderSteps.solvedTimes", V(("c", c), ("p", first), ("x", x))),
        };
        return [new(false, V(("first", first)), opening), new(true, V(("first", first), ("x", x)), closing)];
    }

    /// <summary>
    /// Units of time (specs/029 FR-003): the ladder day, hour, minute, second with the unit asked from (<c>from</c>,
    /// <c>b</c>) and the one asked for (<c>to</c>, <c>c</c>), then the factor between them and which way, then, on the last
    /// step only, the time in the new unit, <c>x</c>. The texts name the units by language-neutral names, <c>s</c>,
    /// <c>min</c>, <c>h</c>, and <c>d</c>, which the app writes as words in the learner's language.
    /// </summary>
    private static List<Raw> TimeLadder(int a, int b, int c)
    {
        var units = TimeUnits.Ladder.ToArray();
        // The size of each step on the ladder, from the top: 24, 60, 60. The app writes them and computes nothing.
        var edges = units.Zip(units.Skip(1), (unit, next) => unit / next).ToArray();
        var factor = TimeUnits.Factor(b, c);
        var down = b > c;
        var x = TimeUnits.Answer(a, b, c);
        var (from, to) = (TimeUnits.Name(b), TimeUnits.Name(c));
        return
        [
            new(false, V(("units", units), ("edges", edges), ("from", b), ("to", c)), new StepText("explain.timeLadder.find", V(("from", from), ("to", to)))),
            new(false, V(("units", units), ("edges", edges), ("from", b), ("to", c), ("factor", factor)), new StepText(down ? "explain.timeLadder.down" : "explain.timeLadder.up", V(("from", from), ("to", to), ("factor", factor)))),
            new(true, V(("units", units), ("edges", edges), ("from", b), ("to", c), ("factor", factor), ("x", x)), new StepText(down ? "explain.timeLadder.times" : "explain.timeLadder.divided", V(("a", a), ("from", from), ("to", to), ("factor", factor), ("x", x)))),
        ];
    }

    /// <summary>
    /// The volume of a box (specs/034 FR-003): the box, <c>length</c>, <c>width</c>, and <c>height</c>; then the cubes in
    /// its bottom layer, <c>base</c>; then, on the last step only, a layer for each centimetre of height, the volume
    /// <c>x</c>. The app draws the box from these and computes nothing.
    /// </summary>
    private static List<Raw> CuboidLayers(int a, int b, int c)
    {
        var layer = Cuboid.Base(a, b);
        var x = Cuboid.Answer(a, b, c);
        var box = new[] { ("length", (object)a), ("width", b), ("height", c) };
        // A box one layer high holds just its bottom layer, so the cubes in that layer are the answer: the second step
        // marks the layer and leaves the multiplying to the last (PR 115 review).
        Raw second = c == 1
            ? new(false, V([.. box, ("layer", true)]), new StepText("explain.cuboid.oneLayer", V(("a", a), ("b", b))))
            : new(false, V([.. box, ("base", layer)]), new StepText("explain.cuboid.base", V(("a", a), ("b", b), ("base", layer))));
        return
        [
            new(false, V(box), new StepText("explain.cuboid.start", V())),
            second,
            new(true, V([.. box, ("base", layer), ("x", x)]), new StepText("explain.cuboid.solved", V(("base", layer), ("c", c), ("x", x)))),
        ];
    }

    /// <summary>
    /// The surface area of a box (specs/035 FR-003): the box, <c>length</c>, <c>width</c>, and <c>height</c>; then each
    /// pair of faces in turn, marked by <c>face</c>, with the area of one of them: the top and the bottom, <c>top</c>; the
    /// front and the back, <c>front</c>; the two ends, <c>side</c>; then, on the last step only, the three pairs added, the
    /// surface area <c>x</c>. The app draws the box from these and computes nothing.
    /// </summary>
    private static List<Raw> CuboidFaces(int a, int b, int c)
    {
        var top = CuboidSurface.Face(a, b);
        var front = CuboidSurface.Face(a, c);
        var end = CuboidSurface.Face(b, c);
        var x = CuboidSurface.Answer(a, b, c);
        var box = new[] { ("length", (object)a), ("width", b), ("height", c) };
        return
        [
            new(false, V(box), new StepText("explain.surface.start", V())),
            new(false, V([.. box, ("face", "top"), ("top", top)]), new StepText("explain.surface.top", V(("a", a), ("b", b), ("area", top), ("pair", 2 * top)))),
            new(false, V([.. box, ("face", "front"), ("top", top), ("front", front)]), new StepText("explain.surface.front", V(("a", a), ("c", c), ("area", front), ("pair", 2 * front)))),
            new(false, V([.. box, ("face", "side"), ("top", top), ("front", front), ("side", end)]), new StepText("explain.surface.side", V(("b", b), ("c", c), ("area", end), ("pair", 2 * end)))),
            new(true, V([.. box, ("top", top), ("front", front), ("side", end), ("x", x)]), new StepText("explain.surface.solved", V(("top", 2 * top), ("front", 2 * front), ("side", 2 * end), ("x", x)))),
        ];
    }

    /// <summary>
    /// The mean (specs/033 FR-003): three bars, <c>values</c>; then their sum, <c>sum</c>; then, on the last step only, the
    /// sum shared among three, the height all three bars have when evened out, <c>x</c>. The app draws the bars from these
    /// and computes nothing.
    /// </summary>
    private static List<Raw> MeanBars(int a, int b, int c)
    {
        int[] values = [a, b, c];
        var sum = Mean.Sum(a, b, c);
        var x = Mean.Answer(a, b, c);
        return
        [
            new(false, V(("values", values)), new StepText("explain.meanBars.start", V())),
            new(false, V(("values", values), ("sum", sum)), new StepText("explain.meanBars.sum", V(("a", a), ("b", b), ("c", c), ("s", sum)))),
            new(true, V(("values", values), ("sum", sum), ("x", x)), new StepText("explain.meanBars.solved", V(("s", sum), ("x", x)))),
        ];
    }

    /// <summary>
    /// The missing number from the mean (specs/043 FR-003): the two bars given, <c>values</c>, and the mean, <c>mean</c>,
    /// with the third bar unknown; then the sum of all three, <c>together</c>, and of the two given, <c>known</c>; then, on
    /// the last step only, the third number, <c>x</c>. The app draws the bars from these and computes nothing.
    /// </summary>
    private static List<Raw> MeanMissingBars(int a, int b, int c)
    {
        int[] values = [b, c];
        var total = MeanMissing.Total(a);
        var known = MeanMissing.Known(b, c);
        var x = MeanMissing.Answer(a, b, c);
        return
        [
            new(false, V(("values", values), ("mean", a)), new StepText("explain.missing.start", V(("a", a), ("b", b), ("c", c)))),
            new(false, V(("values", values), ("mean", a), ("together", total), ("known", known)), new StepText("explain.missing.total", V(("a", a), ("t", total), ("b", b), ("c", c), ("k", known)))),
            new(true, V(("values", values), ("mean", a), ("together", total), ("known", known), ("x", x)), new StepText("explain.missing.solved", V(("t", total), ("k", known), ("x", x)))),
        ];
    }

    /// <summary>
    /// The height of a box from its volume (specs/042 FR-003): the box, <c>volume</c>, <c>length</c>, and <c>width</c>;
    /// then the cubes in its bottom layer, <c>base</c>; then, on the last step only, the height, <c>x</c>, as that many
    /// layers. The app draws the box from these and computes nothing.
    /// </summary>
    private static List<Raw> BoxHeightLayers(int a, int b, int c)
    {
        var layer = BoxHeight.Base(b, c);
        var x = BoxHeight.Answer(a, b, c);
        var box = new[] { ("volume", (object)a), ("length", b), ("width", c) };
        return
        [
            new(false, V(box), new StepText("explain.height.start", V(("a", a), ("b", b), ("c", c)))),
            new(false, V([.. box, ("base", layer)]), new StepText("explain.height.base", V(("b", b), ("c", c), ("base", layer)))),
            new(true, V([.. box, ("base", layer), ("x", x)]), new StepText("explain.height.solved", V(("a", a), ("base", layer), ("x", x)))),
        ];
    }

    /// <summary>
    /// A side from the area (specs/041 FR-003): the rectangle with its area, <c>area</c>, and the side given,
    /// <c>side</c>; then one row of 1 cm² squares along that side, <c>row</c>; then, on the last step only, the other
    /// side, <c>x</c>, as that many rows. The app draws the squares from these and computes nothing.
    /// </summary>
    private static List<Raw> AreaSideGrid(int a, int b)
    {
        var x = AreaSide.Answer(a, b);
        var given = new[] { ("area", (object)a), ("side", b) };
        return
        [
            new(false, V(given), new StepText("explain.width.start", V(("a", a), ("b", b)))),
            new(false, V([.. given, ("row", b)]), new StepText("explain.width.row", V(("b", b)))),
            new(true, V([.. given, ("row", b), ("x", x)]), new StepText("explain.width.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// A side from the perimeter (specs/040 FR-003): a sketch of the rectangle with its perimeter, <c>perimeter</c>, and
    /// the side given, <c>side</c>, on two sides; then half the perimeter, <c>half</c>, one side of each length; then,
    /// on the last step only, the other side, <c>x</c>. The app draws the sketch from these and computes nothing.
    /// </summary>
    private static List<Raw> PerimeterSideFigure(int a, int b)
    {
        var half = PerimeterSide.Half(a);
        var x = PerimeterSide.Answer(a, b);
        var given = new[] { ("perimeter", (object)a), ("side", b) };
        return
        [
            new(false, V(given), new StepText("explain.side.start", V(("a", a), ("b", b)))),
            new(false, V([.. given, ("half", half)]), new StepText("explain.side.half", V(("a", a), ("h", half)))),
            new(true, V([.. given, ("half", half), ("x", x)]), new StepText("explain.side.solved", V(("b", b), ("h", half), ("x", x)))),
        ];
    }

    /// <summary>
    /// A price cut by a percent (specs/039 FR-003): a bar for the price, <c>price</c> kr, with the part the percent
    /// cuts, <c>percent</c>, marked at its end; then that part in kroner, <c>cut</c>; then, on the last step only, the
    /// new price, <c>x</c>. At 50 % the cut is the new price, so the cut and the new price come on one last step. The
    /// app draws the bar from these and computes nothing.
    /// </summary>
    private static List<Raw> DiscountBar(int a, int b)
    {
        var cut = Discount.Cut(a, b);
        var x = Discount.Answer(a, b);
        var bar = new[] { ("price", (object)a), ("percent", b) };
        var start = new Raw(false, V(bar), new StepText("explain.discount.start", V(("a", a), ("b", b))));
        if (cut == x)
        {
            return [start, new(true, V([.. bar, ("cut", cut), ("x", x)]), new StepText("explain.discount.half", V(("a", a), ("b", b), ("d", cut), ("x", x))))];
        }

        return
        [
            start,
            new(false, V([.. bar, ("cut", cut)]), new StepText("explain.discount.cut", V(("a", a), ("b", b), ("d", cut)))),
            new(true, V([.. bar, ("cut", cut), ("x", x)]), new StepText("explain.discount.solved", V(("a", a), ("d", cut), ("x", x)))),
        ];
    }

    /// <summary>
    /// A price raised by a percent (specs/044 FR-003): a bar for the price, <c>price</c> kr, which is 100 %, with the
    /// part the percent adds, <c>percent</c>, at its end; then that part in kroner, <c>rise</c>; then, on the last step
    /// only, the new price, <c>x</c>. The app draws the bar from these and computes nothing.
    /// </summary>
    /// <summary>
    /// Finding the percent (specs/045 FR-003): a bar for the whole, <c>whole</c>, which is 100 %, with the part,
    /// <c>part</c>, coloured; then the same bar cut into <c>bottom</c> equal parts, <c>top</c> of them coloured, the
    /// fraction in lowest terms; then, on the last step only, the percent each part is, <c>each</c>, and the answer,
    /// <c>x</c>. The app draws the bar from these and computes nothing.
    /// </summary>
    /// <summary>
    /// The whole from a part and its percent (specs/046 FR-003): a bar for all the pupils, 100 %, with the part,
    /// <c>part</c> pupils and <c>percent</c> %, coloured; then the same bar cut into <c>bottom</c> equal parts, <c>top</c>
    /// of them coloured, and the pupils in one part, <c>each</c>; then, on the last step only, all the pupils, <c>x</c>.
    /// The app draws the bar from these and computes nothing.
    /// </summary>
    private static List<Raw> PercentWholeBar(int a, int b)
    {
        var (p, q) = (PercentWhole.Top(b), PercentWhole.Bottom(b));
        var each = PercentWhole.Each(a, b);
        var x = PercentWhole.Answer(a, b);
        var bar = new[] { ("part", (object)a), ("percent", b) };
        var cut = p == 1
            ? new StepText("explain.percentWhole.partsOne", V(("a", a), ("b", b), ("q", q)))
            : new StepText("explain.percentWhole.parts", V(("a", a), ("b", b), ("p", p), ("q", q), ("e", each)));
        return
        [
            new(false, V(bar), new StepText("explain.percentWhole.start", V(("a", a), ("b", b)))),
            new(false, V([.. bar, ("top", p), ("bottom", q), ("each", each)]), cut),
            new(true, V([.. bar, ("top", p), ("bottom", q), ("each", each), ("x", x)]), new StepText("explain.percentWhole.solved", V(("q", q), ("e", each), ("x", x)))),
        ];
    }

    /// <summary>
    /// The percentage a price is cut by (specs/047 FR-003): a strip for the old price, <c>price</c> kr, 100 %, with the
    /// new price, <c>now</c> kr, and the cut at its right end coloured; then the cut, <c>cut</c> kr, as a fraction of the
    /// old price in lowest terms, the strip cut into <c>bottom</c> equal parts, <c>top</c> of them coloured; then, on the
    /// last step only, the percent of one part, <c>each</c>, and the answer, <c>x</c>. The app draws the strip from these
    /// and computes nothing.
    /// </summary>
    private static List<Raw> CutPercentBar(int a, int b)
    {
        var d = CutPercent.Cut(a, b);
        var (p, q) = (CutPercent.Top(a, b), CutPercent.Bottom(a, b));
        var each = CutPercent.Each(a, b);
        var x = CutPercent.Answer(a, b);
        var bar = new[] { ("price", (object)a), ("now", b) };
        var cut = p == d
            ? new StepText("explain.cutPercent.parts", V(("a", a), ("b", b), ("d", d)))
            : new StepText("explain.cutPercent.simplify", V(("a", a), ("b", b), ("d", d), ("p", p), ("q", q)));
        return
        [
            new(false, V(bar), new StepText("explain.cutPercent.start", V(("a", a), ("b", b)))),
            new(false, V([.. bar, ("cut", d), ("top", p), ("bottom", q)]), cut),
            new(true, V([.. bar, ("cut", d), ("top", p), ("bottom", q), ("each", each), ("x", x)]), p == 1
                ? new StepText("explain.cutPercent.solvedOne", V(("q", q), ("x", x)))
                : new StepText("explain.cutPercent.solved", V(("p", p), ("q", q), ("e", each), ("x", x)))),
        ];
    }

    /// <summary>
    /// The percentage a price is raised by (specs/048 FR-003): a strip for the new price, <c>now</c> kr, with the old
    /// price, <c>price</c> kr, 100 %, from its left end and the rise coloured at its right end; then the rise, <c>rise</c>
    /// kr, as a fraction of the old price in lowest terms, the old price cut into <c>bottom</c> equal parts and the rise
    /// into <c>top</c> parts of the same size; then, on the
    /// last step only, the percent of one part, <c>each</c>, and the answer, <c>x</c>. The app draws the strip from these
    /// and computes nothing.
    /// </summary>
    private static List<Raw> RisePercentBar(int a, int b)
    {
        var d = RisePercent.Rise(a, b);
        var (p, q) = (RisePercent.Top(a, b), RisePercent.Bottom(a, b));
        var each = RisePercent.Each(a, b);
        var x = RisePercent.Answer(a, b);
        var bar = new[] { ("price", (object)a), ("now", b) };
        var rise = p == d
            ? new StepText("explain.risePercent.parts", V(("a", a), ("b", b), ("d", d)))
            : new StepText("explain.risePercent.simplify", V(("a", a), ("b", b), ("d", d), ("p", p), ("q", q)));
        return
        [
            new(false, V(bar), new StepText("explain.risePercent.start", V(("a", a), ("b", b)))),
            new(false, V([.. bar, ("rise", d), ("top", p), ("bottom", q)]), rise),
            new(true, V([.. bar, ("rise", d), ("top", p), ("bottom", q), ("each", each), ("x", x)]), p == 1
                ? new StepText("explain.risePercent.solvedOne", V(("q", q), ("x", x)))
                : new StepText("explain.risePercent.solved", V(("p", p), ("q", q), ("e", each), ("x", x)))),
        ];
    }

    private static List<Raw> FindPercentBar(int a, int b)
    {
        var (p, q) = (FindPercent.Top(a, b), FindPercent.Bottom(a, b));
        var each = FindPercent.Each(a, b);
        var x = FindPercent.Answer(a, b);
        var bar = new[] { ("part", (object)a), ("whole", b) };
        var cut = p == a
            ? new StepText("explain.findPercent.parts", V(("a", a), ("b", b)))
            : new StepText("explain.findPercent.simplify", V(("a", a), ("b", b), ("p", p), ("q", q)));
        return
        [
            new(false, V(bar), new StepText("explain.findPercent.start", V(("a", a), ("b", b)))),
            new(false, V([.. bar, ("top", p), ("bottom", q)]), cut),
            new(true, V([.. bar, ("top", p), ("bottom", q), ("each", each), ("x", x)]), p == 1
                ? new StepText("explain.findPercent.solvedOne", V(("q", q), ("x", x)))
                : new StepText("explain.findPercent.solved", V(("p", p), ("q", q), ("e", each), ("x", x)))),
        ];
    }


    private static List<Raw> MarkupBar(int a, int b)
    {
        var rise = Markup.Rise(a, b);
        var x = Markup.Answer(a, b);
        var bar = new[] { ("price", (object)a), ("percent", b) };
        return
        [
            new(false, V(bar), new StepText("explain.markup.start", V(("a", a), ("b", b)))),
            new(false, V([.. bar, ("rise", rise)]), new StepText("explain.markup.rise", V(("a", a), ("b", b), ("r", rise)))),
            new(true, V([.. bar, ("rise", rise), ("x", x)]), new StepText("explain.markup.solved", V(("a", a), ("r", rise), ("x", x)))),
        ];
    }

    /// <summary>
    /// The distance from a speed and a time (specs/052 FR-003): a road cut into <c>hours</c> equal parts, one for each
    /// hour; then each part's length, <c>km</c>, which is the speed; then, on the last step only, the whole road, <c>x</c>.
    /// The app draws the road from these and computes nothing.
    /// </summary>
    private static List<Raw> DistanceBar(int a, int b)
    {
        var x = Distance.Answer(a, b);
        var road = new[] { ("speed", (object)a), ("hours", b) };
        return
        [
            new(false, V(road), new StepText("explain.distance.start", V(("a", a), ("b", b)))),
            new(false, V([.. road, ("km", a)]), new StepText("explain.distance.each", V(("a", a), ("b", b)))),
            new(true, V([.. road, ("km", a), ("x", x)]), new StepText("explain.distance.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// The slope of a line through two points (specs/053 FR-003): the two points on a grid, joined by the line; then
    /// the steps from the first point to the second, <c>run</c> to the right and <c>rise</c> up, or down when it is
    /// below 0; then, on the last step only, the slope, <c>x</c>. The app draws the grid from these and computes nothing.
    /// </summary>
    private static List<Raw> SlopeGrid(int a, int b, int c, int d)
    {
        var (run, rise, x) = (Slope.Run(a, c), Slope.Rise(b, d), Slope.Answer(a, b, c, d));
        var points = new[] { ("a", (object)a), ("b", b), ("c", c), ("d", d) };
        var steps = rise > 0
            ? new StepText("explain.slope.up", V(("run", run), ("rise", rise)))
            : new StepText("explain.slope.down", V(("run", run), ("fall", -rise)));
        return
        [
            new(false, V(points), new StepText("explain.slope.start", V(points))),
            new(false, V([.. points, ("run", run), ("rise", rise)]), steps),
            new(true, V([.. points, ("run", run), ("rise", rise), ("x", x)]), new StepText("explain.slope.solved", V(("run", run), ("rise", rise), ("x", x)))),
        ];
    }

    /// <summary>
    /// Where a line through two points crosses the y axis (specs/055 FR-003): the two points on a grid, joined by the
    /// line; then the steps from the first point to the second, <c>run</c> to the right and <c>rise</c> up, or down when
    /// it is below 0, and the slope, <c>m</c>; then, on the last step only, the line drawn back to the y axis and the
    /// intercept, <c>x</c>. The app draws the grid from these and computes nothing.
    /// </summary>
    private static List<Raw> InterceptGrid(int a, int b, int c, int d)
    {
        var (run, rise, m, x) = (Intercept.Run(a, c), Intercept.Rise(b, d), Intercept.Slope(a, b, c, d), Intercept.Answer(a, b, c, d));
        var points = new[] { ("a", (object)a), ("b", b), ("c", c), ("d", d) };
        var steps = rise > 0
            ? new StepText("explain.intercept.up", V(("run", run), ("rise", rise), ("m", m)))
            : new StepText("explain.intercept.down", V(("run", run), ("fall", -rise), ("m", m)));
        return
        [
            new(false, V(points), new StepText("explain.intercept.start", V(points))),
            new(false, V([.. points, ("run", run), ("rise", rise), ("m", m)]), steps),
            new(true, V([.. points, ("run", run), ("rise", rise), ("m", m), ("x", x)]), new StepText("explain.intercept.solved", V(("a", a), ("b", b), ("m", m), ("x", x)))),
        ];
    }

    /// <summary>
    /// The range (specs/054 FR-003): the four numbers on a number line, as the question gives them; then the smallest,
    /// <c>low</c>, and the largest, <c>high</c>; then, on the last step only, the range, <c>x</c>, the distance between
    /// them. The app draws the line from these and computes nothing.
    /// </summary>
    private static List<Raw> RangeLine(int a, int b, int c, int d)
    {
        var (low, high, x) = (DataRange.Low(a, b, c, d), DataRange.High(a, b, c, d), DataRange.Answer(a, b, c, d));
        var numbers = new[] { ("a", (object)a), ("b", b), ("c", c), ("d", d) };
        return
        [
            new(false, V(numbers), new StepText("explain.range.start", V(numbers))),
            new(false, V([.. numbers, ("low", low), ("high", high)]), new StepText("explain.range.ends", V(("low", low), ("high", high)))),
            new(true, V([.. numbers, ("low", low), ("high", high), ("x", x)]), new StepText("explain.range.solved", V(("low", low), ("high", high), ("x", x)))),
        ];
    }

    /// <summary>
    /// A term of a sequence (specs/058 FR-003): the three terms given with the change between them, <c>change</c>; then the
    /// <c>steps</c> from the first term to term number <c>position</c>, one fewer than its number; then, on the last step
    /// only, what the steps come to, <c>moved</c>, and the term, <c>x</c>. <c>size</c> is the change without its sign, so a
    /// falling sequence is worked out with a minus. The app draws the terms from these and computes nothing.
    /// </summary>
    private static List<Raw> SequenceSteps(int a, int b, int c, int d)
    {
        var (change, size, steps, moved, x) = (NumberSequence.Change(a, b), NumberSequence.Size(a, b), NumberSequence.Steps(d), NumberSequence.Moved(a, b, d), NumberSequence.Answer(a, b, d));
        var way = change > 0 ? "Rising" : "Falling";
        var terms = new[] { ("first", (object)a), ("second", b), ("third", c), ("position", d), ("change", change) };
        return
        [
            new(false, V(terms), new StepText($"explain.sequence.change{way}", V(("a", a), ("b", b), ("c", c), ("s", size)))),
            new(false, V([.. terms, ("steps", steps)]), new StepText("explain.sequence.steps", V(("n", d), ("k", steps)))),
            new(true, V([.. terms, ("steps", steps), ("size", size), ("moved", moved), ("x", x)]), new StepText($"explain.sequence.solved{way}", V(("a", a), ("n", d), ("k", steps), ("s", size), ("m", moved), ("x", x)))),
        ];
    }

    /// <summary>
    /// The median (specs/056 FR-003): the four numbers on a number line, as the question gives them; then the four in
    /// order, <c>p</c>, <c>q</c>, <c>r</c>, and <c>s</c>, with the two in the middle, <c>low</c> and <c>high</c>, marked;
    /// then, on the last step only, their sum, <c>sum</c>, and the median, <c>x</c>, midway between them. The app draws
    /// the line from these and computes nothing (Codex review).
    /// </summary>
    private static List<Raw> MedianLine(int a, int b, int c, int d)
    {
        var sorted = Median.Sorted(a, b, c, d);
        var ((low, high), x) = (Median.Middle(a, b, c, d), Median.Answer(a, b, c, d));
        var numbers = new[] { ("a", (object)a), ("b", b), ("c", c), ("d", d) };
        var order = new[] { ("p", (object)sorted[0]), ("q", sorted[1]), ("r", sorted[2]), ("s", sorted[3]) };
        return
        [
            new(false, V(numbers), new StepText("explain.median.start", V(numbers))),
            new(false, V([.. numbers, ("low", low), ("high", high)]), new StepText("explain.median.middle", V(order))),
            new(true, V([.. numbers, ("low", low), ("high", high), ("sum", low + high), ("x", x)]), new StepText("explain.median.solved", V(("low", low), ("high", high), ("sum", low + high), ("x", x)))),
        ];
    }

    /// <summary>
    /// Sharing in a ratio (specs/038 FR-003): a bar of <c>first + second</c> equal parts, Ada's <c>first</c> and Ben's
    /// <c>second</c>, the whole <c>whole</c> kr; then each part's size, <c>part</c>; then, on the last step only, Ada's
    /// share, <c>x</c>. When Ada has one part, that part is her share, so the part and the share come on one last step.
    /// The app draws the bar from these and computes nothing.
    /// </summary>
    private static List<Raw> RatioBar(int a, int b, int c)
    {
        var part = RatioShare.Part(a, b, c);
        var x = RatioShare.Answer(a, b, c);
        var bar = new[] { ("first", (object)a), ("second", b), ("whole", c) };
        var start = new Raw(false, V(bar), new StepText("explain.ratio.start", V(("a", a), ("b", b), ("c", c), ("n", a + b))));
        if (a == 1)
        {
            return [start, new(true, V([.. bar, ("part", part), ("x", x)]), new StepText("explain.ratio.single", V(("c", c), ("n", a + b), ("p", part), ("x", x))))];
        }

        return
        [
            start,
            new(false, V([.. bar, ("part", part)]), new StepText("explain.ratio.part", V(("c", c), ("n", a + b), ("p", part)))),
            new(true, V([.. bar, ("part", part), ("x", x)]), new StepText("explain.ratio.solved", V(("a", a), ("p", part), ("x", x)))),
        ];
    }

    /// <summary>
    /// Going through one (specs/037 FR-003): a table of numbers and prices, with what <c>count</c> things cost, <c>price</c>,
    /// and the number asked about, <c>asked</c>; then a row for one, its price <c>one</c>; then, on the last
    /// step only, the price of the number asked about, <c>x</c>. The app writes the table from these and computes nothing.
    /// </summary>
    private static List<Raw> RateTable(int a, int b, int c)
    {
        var one = UnitRate.One(a, b);
        var x = UnitRate.Answer(a, b, c);
        var table = new[] { ("count", (object)a), ("price", b), ("asked", c) };
        return
        [
            new(false, V(table), new StepText("explain.rate.start", V(("a", a), ("b", b), ("c", c)))),
            new(false, V([.. table, ("one", one)]), new StepText("explain.rate.one", V(("a", a), ("b", b), ("u", one)))),
            new(true, V([.. table, ("one", one), ("x", x)]), new StepText("explain.rate.solved", V(("c", c), ("u", one), ("x", x)))),
        ];
    }

    /// <summary>
    /// The area of a triangle (specs/036 FR-003): the triangle on a centimetre grid, its <c>base</c>, its <c>height</c>, and
    /// where its top corner stands, <c>apex</c>; then the rectangle around it, base times height, <c>rectangle</c>; then the
    /// height cutting the rectangle in two, each part halved by a side of the triangle, <c>mark</c>; then, on the last step
    /// only, half the rectangle, the area <c>x</c>. The app draws the triangle from these and computes nothing.
    /// </summary>
    private static List<Raw> TriangleHalf(int g, int h)
    {
        var rectangle = TriangleArea.Rectangle(g, h);
        var x = TriangleArea.Answer(g, h);
        var shape = new[] { ("base", (object)g), ("height", h), ("apex", TriangleArea.Apex(g)) };
        return
        [
            new(false, V(shape), new StepText("explain.triangle.start", V(("g", g), ("h", h)))),
            new(false, V([.. shape, ("rectangle", rectangle)]), new StepText("explain.triangle.rectangle", V(("g", g), ("h", h), ("r", rectangle)))),
            new(false, V([.. shape, ("rectangle", rectangle), ("mark", "halves")]), new StepText("explain.triangle.halves", V())),
            new(true, V([.. shape, ("rectangle", rectangle), ("x", x)]), new StepText("explain.triangle.solved", V(("g", g), ("h", h), ("r", rectangle), ("x", x)))),
        ];
    }

    /// <summary>
    /// The area of a parallelogram (specs/049 FR-003): the parallelogram on a centimetre grid, its <c>base</c>, its
    /// <c>height</c>, and how far its top side stands to the right, <c>shift</c>; then the triangle left of the height
    /// marked, <c>mark</c> "cut"; then that triangle moved to the right end, where the figure is a rectangle as long as the
    /// base and as high as the height, <c>mark</c> "moved"; then, on the last step only, base times height, the area
    /// <c>x</c>. The app draws the figure from these and computes nothing.
    /// </summary>
    private static List<Raw> ParallelogramMove(int g, int h)
    {
        var shape = new[] { ("base", (object)g), ("height", h), ("shift", ParallelogramArea.Shift(g)) };
        return
        [
            new(false, V(shape), new StepText("explain.parallelogram.start", V(("g", g), ("h", h)))),
            new(false, V([.. shape, ("mark", "cut")]), new StepText("explain.parallelogram.cut", V())),
            new(false, V([.. shape, ("mark", "moved")]), new StepText("explain.parallelogram.moved", V(("g", g), ("h", h)))),
            new(true, V([.. shape, ("mark", "moved"), ("x", ParallelogramArea.Answer(g, h))]), new StepText("explain.parallelogram.solved", V(("g", g), ("h", h), ("x", ParallelogramArea.Answer(g, h))))),
        ];
    }

    /// <summary>
    /// The area of a trapezoid (specs/050 FR-003): the trapezoid on a centimetre grid, its <c>bottom</c>, its <c>top</c>,
    /// its <c>height</c>, and where its top starts, <c>shift</c>; then a copy turned upside down beside it, so the two make
    /// a parallelogram whose base is the two parallel sides added, <c>sum</c>, <c>mark</c> "copy"; then that
    /// parallelogram's area, <c>whole</c>; then, on the last step only, half of it, the area <c>x</c>. The app draws the
    /// figure from these and computes nothing.
    /// </summary>
    private static List<Raw> TrapezoidDouble(int a, int b, int c)
    {
        var sum = a + b;
        var whole = TrapezoidArea.Whole(a, b, c);
        var x = TrapezoidArea.Answer(a, b, c);
        var shape = new[] { ("bottom", (object)a), ("top", b), ("height", c), ("shift", TrapezoidArea.Shift(a, b)) };
        return
        [
            new(false, V(shape), new StepText("explain.trapezoid.start", V(("a", a), ("b", b), ("h", c)))),
            new(false, V([.. shape, ("mark", "copy"), ("sum", sum)]), new StepText("explain.trapezoid.copy", V(("a", a), ("b", b), ("s", sum)))),
            new(false, V([.. shape, ("mark", "copy"), ("sum", sum), ("whole", whole)]), new StepText("explain.trapezoid.whole", V(("s", sum), ("h", c), ("w", whole)))),
            new(true, V([.. shape, ("sum", sum), ("whole", whole), ("x", x)]), new StepText("explain.trapezoid.solved", V(("w", whole), ("x", x)))),
        ];
    }

    /// <summary>
    /// The area of a circle (specs/077 FR-003): the circle with its <c>radius</c>, or its <c>diameter</c> and then its radius; then
    /// the circle cut into equal pieces laid side by side, almost a rectangle as high as the radius and as long as <c>half</c>
    /// the circumference; then, on the last step only, the area <c>x</c>. The app draws the figure from these and computes nothing.
    /// </summary>
    private static List<Raw> CircleSectors(int a, int b)
    {
        var r = CircleArea.Radius(a, b);
        var half = DecimalText.OfHundredths(CircleCircumference.Pi * r);
        var x = DecimalText.OfHundredths(CircleArea.Answer(a, b));
        var across = b == CircleCircumference.Diameter;
        (string, object)[] known = across ? [("diameter", a), ("radius", r)] : [("radius", r)];
        List<Raw> steps = across
            ? [
                new(false, V(("diameter", a)), new StepText("explain.circleArea.startDiameter", V(("a", a)))),
                new(false, V(known), new StepText("explain.circleArea.radius", V(("a", a), ("r", r)))),
            ]
            : [new(false, V(known), new StepText("explain.circleArea.startRadius", V(("a", a))))];
        return
        [
            .. steps,
            new(false, V([.. known, ("half", half)]), new StepText("explain.circleArea.sectors", V(("r", r), ("h", half)))),
            new(true, V([.. known, ("half", half), ("x", x)]), new StepText("explain.circleArea.solved", V(("r", r), ("h", half), ("x", x)))),
        ];
    }

    /// <summary>
    /// A circle's diameter or radius from its circumference (specs/078 FR-003): the circle and its circumference as a line,
    /// <c>around</c>; then how many <c>times</c> the diameter fits along it; then the <c>diameter</c>, and for a radius half of
    /// it, <c>radius</c>. Only the last step names the answer, <c>x</c>. The app draws the figure from these and computes nothing.
    /// </summary>
    private static List<Raw> CircleMeasured(int a, int b)
    {
        var d = CircleMeasure.Across(a);
        var around = DecimalText.OfHundredths(a);
        (string, object)[] known = [("around", around), ("times", "3.14")];
        List<Raw> steps =
        [
            new(false, V(("around", around)), new StepText("explain.circleMeasure.start", V(("c", around)))),
            new(false, V(known), new StepText("explain.circleMeasure.times", V(("c", around)))),
        ];
        return b == CircleCircumference.Diameter
            ? [.. steps, new(true, V([.. known, ("diameter", d), ("x", d)]), new StepText("explain.circleMeasure.solved", V(("c", around), ("d", d))))]
            :
            [
                .. steps,
                new(false, V([.. known, ("diameter", d)]), new StepText("explain.circleMeasure.diameter", V(("c", around), ("d", d)))),
                new(true, V([.. known, ("diameter", d), ("radius", d / 2), ("x", d / 2)]), new StepText("explain.circleMeasure.radius", V(("d", d), ("x", d / 2)))),
            ];
    }

    /// <summary>
    /// The volume of a cylinder (specs/079 FR-003): the cylinder with the length given and its <c>height</c>; from a diameter, the
    /// <c>radius</c>, half of it; then the area of the bottom, <c>bottom</c>, which is also how many cubic centimetres a layer
    /// 1 cm high holds. Only the last step names the volume, <c>x</c>. The app draws the figure from these and computes nothing.
    /// </summary>
    private static List<Raw> CylinderFilled(int a, int b, int c)
    {
        var r = Cylinder.Radius(a, c);
        var bottom = DecimalText.OfHundredths(CircleCircumference.Pi * r * r);
        var x = DecimalText.OfHundredths(Cylinder.Answer(a, b, c));
        List<Raw> steps = c == CircleCircumference.Diameter
            ?
            [
                new(false, V(("diameter", a), ("height", b)), new StepText("explain.cylinder.startDiameter", V(("a", a), ("b", b)))),
                new(false, V(("diameter", a), ("height", b), ("radius", r)), new StepText("explain.cylinder.radius", V(("a", a), ("r", r)))),
            ]
            : [new(false, V(("height", b), ("radius", r)), new StepText("explain.cylinder.startRadius", V(("a", a), ("b", b))))];
        (string, object)[] known = c == CircleCircumference.Diameter ? [("diameter", a), ("height", b), ("radius", r)] : [("height", b), ("radius", r)];
        return
        [
            .. steps,
            new(false, V([.. known, ("bottom", bottom)]), new StepText("explain.cylinder.bottom", V(("r", r), ("g", bottom)))),
            new(true, V([.. known, ("bottom", bottom), ("x", x)]), new StepText("explain.cylinder.solved", V(("b", b), ("g", bottom), ("x", x)))),
        ];
    }

    /// <summary>
    /// The time from a distance and a speed (specs/080 FR-003): the road, <c>distance</c> km, and the <c>speed</c>; then the first
    /// <c>hour</c> of it; and on the last step all the <c>whole</c> hours, the <c>rest</c> in km when half an hour is left, and the
    /// time, <c>x</c>. The app draws the road from these and computes nothing.
    /// </summary>
    private static List<Raw> RoadHours(int a, int b)
    {
        var (whole, rest) = Math.DivRem(a, b);
        var x = DecimalText.OfHundredths(TravelTime.Answer(a, b));
        (string, object)[] known = [("distance", a), ("speed", b)];
        return
        [
            new(false, V(known), new StepText("explain.travelTime.start", V(("a", a), ("b", b)))),
            new(false, V([.. known, ("hour", b)]), new StepText("explain.travelTime.hour", V(("a", a), ("b", b)))),
            rest == 0
                ? new(true, V([.. known, ("hour", b), ("whole", whole), ("x", x)]), new StepText("explain.travelTime.whole", V(("a", a), ("b", b), ("x", x))))
                : new(true, V([.. known, ("hour", b), ("whole", whole), ("rest", rest), ("x", x)]), new StepText("explain.travelTime.half", V(("a", a), ("b", b), ("w", whole), ("r", rest), ("x", x)))),
        ];
    }

    /// <summary>
    /// The speed from a distance and a time (specs/081 FR-003): the road, <c>distance</c> km, cut into its <c>whole</c> hours, with
    /// a <c>half</c> one last when there is one, <c>hours</c> in all; for whole hours then the division; and otherwise the road cut
    /// into <c>halves</c>, half hours of <c>each</c> km. The <c>speed</c>, <c>x</c>, is on the last step only. The app draws the
    /// road from these and computes nothing.
    /// </summary>
    private static List<Raw> RoadSpeed(int a, int b)
    {
        var hours = TravelSpeed.Hours(b);
        var x = TravelSpeed.Answer(a, b);
        (string, object)[] known = [("distance", a), ("hours", hours), ("whole", b / 2), ("half", b % 2)];
        var start = new Raw(false, V(known), new StepText("explain.travelSpeed.start", V(("a", a), ("t", hours))));
        if (b % 2 == 0)
        {
            return
            [
                start,
                new(false, V([.. known, ("divide", b / 2)]), new StepText("explain.travelSpeed.divide", V(("a", a), ("t", hours)))),
                new(true, V([.. known, ("divide", b / 2), ("speed", x), ("x", x)]), new StepText("explain.travelSpeed.whole", V(("a", a), ("t", hours), ("x", x)))),
            ];
        }

        var each = a / b;
        return
        [
            start,
            new(false, V([.. known, ("halves", b), ("each", each)]), new StepText("explain.travelSpeed.halves", V(("a", a), ("t", hours), ("n", b), ("r", each)))),
            new(true, V([.. known, ("halves", b), ("each", each), ("speed", x), ("x", x)]), new StepText("explain.travelSpeed.half", V(("a", a), ("t", hours), ("r", each), ("x", x)))),
        ];
    }

    /// <summary>
    /// A length from a scale (specs/082 FR-003): the <c>scale</c> and the length given, <c>paper</c> in cm or <c>real</c> in its
    /// <c>unit</c>; then how long 1 cm is in reality, <c>each</c>; and on the last step only the other length, <c>x</c>. The app
    /// draws a line for the length, seen on paper and in reality, from these, and computes nothing.
    /// </summary>
    private static List<Raw> ScaleRuler(int a, int b, int c)
    {
        var plan = MapScale.IsPlan(b);
        var each = DecimalText.OfHundredths(MapScale.PerCentimetre(b));
        var paper = MapScale.PaperLength(a, b, c);
        var real = DecimalText.OfHundredths(MapScale.PerCentimetre(b) * paper);
        var scale = MapScale.Spaced(b);
        var given = c == MapScale.Paper ? ("real", (object)real) : ("paper", paper);
        (string, object)[] known = [("scale", scale), ("plan", plan ? 1 : 0), ("unit", MapScale.RealUnit(b)), given];
        var start = new StepText(plan ? "explain.mapScale.startPlan" : "explain.mapScale.startMap", V(("s", scale)));
        var one = plan
            ? new StepText("explain.mapScale.eachPlan", V(("s", scale), ("k", each)))
            : new StepText("explain.mapScale.eachMap", V(("s", scale), ("m", MapScale.Spaced(b / 100)), ("k", each)));
        var solved = c == MapScale.Paper
            ? new Raw(true, V([.. known, ("each", each), ("paper", paper), ("x", paper)]), new StepText(plan ? "explain.mapScale.paperPlan" : "explain.mapScale.paperMap", V(("r", real), ("k", each), ("x", paper))))
            : new Raw(true, V([.. known, ("each", each), ("real", real), ("x", real)]), new StepText(plan ? "explain.mapScale.realPlan" : "explain.mapScale.realMap", V(("a", paper), ("k", each), ("x", real))));
        return [new(false, V(known), start), new(false, V([.. known, ("each", each)]), one), solved];
    }

    /// <summary>
    /// The interest on an amount (specs/083 FR-003): a bar of the <c>years</c>, or of one year cut into equal <c>parts</c> with those
    /// <c>taken</c>; then a year's interest, <c>year</c>, by way of 1 percent; and on the last step only the interest for the whole
    /// time, <c>x</c>, with that of each part, <c>each</c>, when more than one is taken. The app computes nothing.
    /// </summary>
    private static List<Raw> InterestBar(int a, int b, int c)
    {
        var (year, x) = (SimpleInterest.Year(a, b), SimpleInterest.Kroner(a, b, c));
        var whole = SimpleInterest.IsYears(c);
        var (taken, parts) = SimpleInterest.Part(c);
        (string, object)[] known = whole
            ? [("amount", a), ("rate", b), ("years", c / SimpleInterest.InYear)]
            : [("amount", a), ("rate", b), ("months", c), ("parts", parts), ("taken", taken)];
        var start = whole
            ? new StepText("explain.interest.startYears", V(("a", a), ("b", b)))
            : new StepText("explain.interest.startMonths", V(("a", a), ("b", b), ("n", c)));
        var one = new StepText("explain.interest.year", V(("a", a), ("b", b), ("o", a / 100), ("y", year)));
        var solved = whole ? new StepText("explain.interest.years", V(("n", c / SimpleInterest.InYear), ("y", year), ("x", x)))
            : taken == 1 ? new StepText("explain.interest.part", V(("n", c), ("q", parts), ("y", year), ("x", x)))
            : new StepText("explain.interest.parts", V(("n", c), ("p", taken), ("q", parts), ("y", year), ("x", x)));
        return
        [
            new(false, V(known), start),
            new(false, V([.. known, ("year", year)]), one),
            new(true, V(whole || taken == 1 ? [.. known, ("year", year), ("x", x)] : [.. known, ("year", year), ("each", year / parts), ("x", x)]), solved),
        ];
    }

    /// <summary>
    /// The number of combinations (specs/084 FR-003): a grid with a column for each of the <c>first</c> things and a row for each of
    /// the <c>second</c>. With two kinds, the ways of one column, <c>each</c>, come next; with a <c>third</c>, the ways of the whole
    /// grid, <c>pair</c>. On the last step only, the number of ways, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> ChoiceGrid(int a, int b, int c)
    {
        var x = Combinations.Ways(a, b, c);
        if (c == Combinations.NoThird)
        {
            return
            [
                new(false, V(("first", a), ("second", b)), new StepText("explain.combo.startTwo", V(("a", a), ("b", b)))),
                new(false, V(("first", a), ("second", b), ("each", b)), new StepText("explain.combo.eachTwo", V(("b", b)))),
                new(true, V(("first", a), ("second", b), ("each", b), ("x", x)), new StepText("explain.combo.solvedTwo", V(("a", a), ("b", b), ("x", x)))),
            ];
        }

        var pair = a * b;
        return
        [
            new(false, V(("first", a), ("second", b), ("third", c)), new StepText("explain.combo.startThree", V(("a", a), ("b", b)))),
            new(false, V(("first", a), ("second", b), ("third", c), ("pair", pair)), new StepText("explain.combo.pairThree", V(("a", a), ("b", b), ("p", pair)))),
            new(true, V(("first", a), ("second", b), ("third", c), ("pair", pair), ("x", x)), new StepText("explain.combo.solvedThree", V(("c", c), ("p", pair), ("x", x)))),
        ];
    }

    /// <summary>
    /// Powers of the same base multiplied or divided (specs/085 FR-003): the factors of the <c>first</c> power and of the
    /// <c>second</c>, in two rows, or over and under a line when <c>divide</c> is 1. The factors are then counted, or as many
    /// <c>crossed</c> out over the line as under it. On the last step only, the exponent, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> FactorRows(int a, int b, int c)
    {
        var x = PowerRule.Exponent(b, c);
        var second = Math.Abs(c);
        var rows = new[] { ("base", (object)a), ("first", b), ("second", second), ("divide", c < 0 ? 1 : 0) };
        return c < 0
            ?
            [
                new(false, V(rows), new StepText("explain.powerRule.startOver", V(("a", a)))),
                new(false, V([.. rows, ("crossed", second)]), new StepText("explain.powerRule.crossOver", V(("a", a), ("n", second)))),
                new(true, V([.. rows, ("crossed", second), ("x", x)]), new StepText("explain.powerRule.solvedOver", V(("b", b), ("n", second), ("x", x)))),
            ]
            :
            [
                new(false, V(rows), new StepText("explain.powerRule.startTimes", V(("a", a)))),
                new(false, V([.. rows, ("counted", 1)]), new StepText("explain.powerRule.countTimes", V(("b", b), ("n", second)))),
                new(true, V([.. rows, ("counted", 1), ("x", x)]), new StepText("explain.powerRule.solvedTimes", V(("b", b), ("n", second), ("x", x)))),
            ];
    }

    /// <summary>
    /// A number in standard form (specs/086 FR-003): the <c>numbers</c> from the one in front, <c>first</c>, each 10 times the one
    /// before, or a tenth of it when <c>down</c> is 1, which are then <c>counted</c>. The exponent, <c>power</c>, is given from the
    /// first step when the number is to be written out, and the number, <c>number</c>, when the exponent is to be found; the
    /// other, <c>x</c>, on the last step only. The app computes nothing.
    /// </summary>
    private static List<Raw> TensLadder(int a, int b, int c)
    {
        var (first, number, times) = (StandardForm.Front(a), StandardForm.Written(a, b), Math.Abs(b));
        var numbers = Enumerable.Range(0, times + 1).Select(i => StandardForm.Written(a, b < 0 ? -i : i)).ToArray();
        (string, object)[] Drawn(int shown) => [("first", first), ("down", b < 0 ? 1 : 0), ("numbers", numbers[..shown])];
        if (c == StandardForm.WriteOut)
        {
            (string, object) power = ("power", b);
            return
            [
                new(false, V([.. Drawn(1), power]), new StepText("explain.standardForm.writeStart", V(("a", first), ("b", b)))),
                new(false, V([.. Drawn(times), power, ("counted", 1)]), new StepText("explain.standardForm.writeTimes", V())),
                new(true, V([.. Drawn(times + 1), power, ("counted", 1), ("number", number), ("x", StandardForm.Answer(a, b, c))]), new StepText("explain.standardForm.writeSolved", V(("b", b), ("v", number)))),
            ];
        }

        var way = b < 0 ? "small" : "find";
        return
        [
            new(false, V([.. Drawn(1), ("number", number)]), new StepText($"explain.standardForm.{way}Start", V(("a", first), ("v", number)))),
            new(false, V([.. Drawn(times + 1), ("number", number)]), new StepText($"explain.standardForm.{way}Times", V())),
            new(true, V([.. Drawn(times + 1), ("number", number), ("counted", 1), ("power", b), ("x", b)]), new StepText($"explain.standardForm.{way}Solved", b < 0 ? V(("n", times), ("x", b)) : V(("x", b)))),
        ];
    }

    /// <summary>
    /// Like terms (specs/087 FR-003): the terms <c>a</c>, <c>b</c>, and <c>c</c> as tiles, one for each x and one for each 1. The
    /// terms with x are then <c>grouped</c>, and when the last is subtracted, <c>crossed</c> pairs of x and −x are taken away. On
    /// the last step only, the number before x, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> XTiles(int a, int b, int c)
    {
        var (x, size, pairs) = (LikeTerms.Answer(a, c), Math.Abs(c), LikeTerms.Pairs(a, c));
        (string, object)[] tiles = [("a", a), ("b", b), ("c", c)];
        (string, object)[] grouped = [.. tiles, ("grouped", 1)];
        if (c > 0)
        {
            return
            [
                new(false, V(tiles), new StepText("explain.likeTerms.startPlus", V(("a", a), ("b", b), ("c", c)))),
                new(false, V(grouped), new StepText("explain.likeTerms.group", V(("b", b)))),
                new(true, V([.. grouped, ("x", x)]), new StepText("explain.likeTerms.solvedPlus", V(("a", a), ("b", b), ("c", c), ("x", x)))),
            ];
        }

        (string, object)[] crossed = [.. grouped, ("crossed", pairs)];
        return
        [
            new(false, V(tiles), new StepText("explain.likeTerms.startMinus", V(("a", a), ("b", b), ("c", size)))),
            new(false, V(grouped), new StepText("explain.likeTerms.group", V(("b", b)))),
            new(false, V(crossed), new StepText("explain.likeTerms.pairs", V(("n", pairs)))),
            new(true, V([.. crossed, ("x", x)]), new StepText("explain.likeTerms.solvedMinus", V(("a", a), ("b", b), ("c", size), ("x", x)))),
        ];
    }

    /// <summary>
    /// Expanding brackets (specs/088 FR-003): a box with the number <c>a</c> beside it and the two terms in the brackets over it,
    /// <c>b</c> before x and <c>c</c>. Then the number before x, <c>first</c>, and on the last step only, the number without x,
    /// <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> BracketBox(int a, int b, int c)
    {
        var (first, x) = (ExpandBrackets.First(a, b), ExpandBrackets.Answer(a, c));
        (string, object)[] box = [("a", a), ("b", b), ("c", c)];
        (string, object)[] begun = [.. box, ("first", first)];
        return
        [
            new(false, V(box), new StepText("explain.expandBrackets.start", V(("a", a)))),
            new(false, V(begun), b == 1
                ? new StepText("explain.expandBrackets.firstOne", V(("a", a), ("n", first)))
                : new StepText("explain.expandBrackets.first", V(("a", a), ("b", b), ("n", first)))),
            new(true, V([.. begun, ("x", x)]), new StepText(x < 0 ? "explain.expandBrackets.solvedMinus" : "explain.expandBrackets.solvedPlus", V(("a", a), ("c", c), ("x", x), ("n", first), ("v", Math.Abs(x))))),
        ];
    }

    /// <summary>
    /// A number outside brackets (specs/089 FR-003): a box with the two terms in its cells. Then the factors of both numbers,
    /// <c>lists</c>, with the numbers they belong to, <c>of</c>. On the last step only, the factors in both lists, <c>common</c>, the
    /// greatest of them, <c>x</c>, and what is left of each term, <c>first</c> before x and <c>last</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> FactorBox(int a, int b)
    {
        var size = Math.Abs(b);
        var x = FactorOut.Answer(a, b);
        (string, object)[] box = [("a", a), ("b", b)];
        (string, object)[] listed = [.. box, ("of", new[] { a, size }), ("lists", CommonFactors.Lists(QuestionForms.CommonFactor, a, size))];
        return
        [
            new(false, V(box), new StepText("explain.factorOut.start", V(("a", a), ("n", size)))),
            new(false, V(listed), new StepText("explain.factorOut.lists", V(("a", a), ("n", size)))),
            new(true, V([.. listed, ("common", CommonFactors.Common(QuestionForms.CommonFactor, a, size)), ("first", a / x), ("last", b / x), ("x", x)]), new StepText("explain.factorOut.solved", V(("x", x)))),
        ];
    }

    /// <summary>
    /// The growth factor of a change in percent (specs/090 FR-003): a bar for what there was, which is 100 percent. Then one for what
    /// there is after the change, <c>after</c> percent; and on the last step only, that as a decimal, <c>x</c>. The app computes
    /// nothing.
    /// </summary>
    private static List<Raw> GrowthBar(int a, int b)
    {
        var (after, x) = (GrowthFactor.After(a, b), DecimalText.OfHundredths(GrowthFactor.After(a, b)));
        var way = b == GrowthFactor.Down ? "Down" : "Up";
        (string, object)[] change = [("a", a), ("b", b)];
        return
        [
            new(false, V(change), new StepText($"explain.growth.start{way}", V(("a", a)))),
            new(false, V([.. change, ("after", after)]), new StepText($"explain.growth.after{way}", V(("a", a), ("n", after)))),
            new(true, V([.. change, ("after", after), ("x", x)]), new StepText("explain.growth.solved", V(("n", after), ("x", x)))),
        ];
    }

    /// <summary>
    /// An amount after several years of growth (specs/091 FR-003): the amount and the growth <c>factor</c> of a year; then the
    /// <c>amounts</c> after every year but the last; and on the last step only, the last one too, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> GrowthYears(int a, int b, int c)
    {
        var amounts = RepeatedGrowth.Amount(a, b, c);
        var (factor, x) = (DecimalText.OfHundredths(DecimalSum.One + b), amounts[^1]);
        static string Kroner(int n) => RepeatedGrowth.Written(n);
        Raw Step(bool last, int shown, StepText text)
        {
            (string, object)[] known = [("factor", factor), ("amounts", amounts[..shown])];
            return new(last, V(last ? [.. known, ("x", x)] : known), text);
        }

        return
        [
            Step(false, 1, new StepText(b < 0 ? "explain.regrow.startDown" : "explain.regrow.startUp", V(("p", Math.Abs(b)), ("f", factor)))),
            Step(false, c, c == RepeatedGrowth.MinYears
                ? new StepText("explain.regrow.first", V(("f", factor), ("a", Kroner(a)), ("v", Kroner(amounts[1]))))
                : new StepText("explain.regrow.both", V(("f", factor)))),
            Step(true, c + 1, new StepText("explain.regrow.solved", V(("f", factor), ("a", Kroner(amounts[^2])), ("n", c), ("x", Kroner(x))))),
        ];
    }

    /// <summary>
    /// Two equations with two unknowns (specs/092 FR-003): whether to <c>combine</c> them, <c>add</c> or <c>subtract</c>, so that y is
    /// gone; then how many x there are, <c>count</c>, and what they come to, <c>amount</c>; and on the last step only, <c>x</c>.
    /// The app computes nothing.
    /// </summary>
    private static List<Raw> EquationColumns(int a, int b, int c, int d)
    {
        var (add, x) = (b < 0, EquationPair.Answer(a, b, c, d));
        var (count, total) = EquationPair.Together(a, b, c, d);
        (string, object)[] combined = [("combine", add ? "add" : "subtract")];
        (string, object)[] together = [.. combined, ("count", count), ("amount", total)];
        return
        [
            new(false, V(combined), new StepText(add ? "explain.pair.startAdd" : "explain.pair.startSubtract", V())),
            new(false, V(together), new StepText(add ? "explain.pair.added" : "explain.pair.subtracted", V(("m", count), ("n", total)))),
            new(true, V([.. together, ("x", x)]), new StepText("explain.pair.solved", V(("m", count), ("n", total), ("x", x)))),
        ];
    }

    /// <summary>
    /// Subtraction within 20 (specs/093 FR-003): <c>all</c> counters in ten-frames, of which <c>gone</c> are crossed out. Across ten,
    /// the counters over ten go first, so that ten are left, and then the rest. On the last step only, what is left, <c>x</c>. The app
    /// computes nothing.
    /// </summary>
    private static List<Raw> CountersCrossed(int a, int b)
    {
        var (x, over, rest) = (TakeAway.Answer(a, b), TakeAway.OverTen(a, b), TakeAway.Rest(a, b));
        if (over == 0)
        {
            return
            [
                new(false, V(("all", a), ("gone", 0)), new StepText("explain.away.start", V(("a", a)))),
                new(false, V(("all", a), ("gone", b)), new StepText("explain.away.take", V(("b", b)))),
                new(true, V(("all", a), ("gone", b), ("x", x)), new StepText("explain.away.solved", V(("a", a), ("b", b), ("x", x)))),
            ];
        }

        return
        [
            new(false, V(("all", a), ("gone", over)), new StepText("explain.away.toTen", V(("a", a), ("m", over)))),
            new(false, V(("all", a), ("gone", b)), new StepText("explain.away.rest", V(("b", b), ("m", over), ("n", rest)))),
            new(true, V(("all", a), ("gone", b), ("x", x)), new StepText("explain.away.solvedFromTen", V(("a", a), ("b", b), ("n", rest), ("x", x)))),
        ];
    }

    /// <summary>
    /// Adding two-digit numbers (specs/094 FR-003): both numbers as tens and ones. The <c>tens</c> are added first, then the
    /// <c>ones</c>, and on the last step only, the two together, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> TensAndOnes(int a, int b)
    {
        var (tens, ones, x) = (TwoDigitSum.Tens(a, b), TwoDigitSum.Ones(a, b), TwoDigitSum.Answer(a, b));
        return
        [
            new(false, V(("tens", tens)), new StepText("explain.twoSum.tens", V(("m", a - (a % 10)), ("n", b - (b % 10)), ("t", tens)))),
            new(false, V(("tens", tens), ("ones", ones)), new StepText("explain.twoSum.ones", V(("m", a % 10), ("n", b % 10), ("e", ones)))),
            new(true, V(("tens", tens), ("ones", ones), ("x", x)), new StepText("explain.twoSum.solved", V(("t", tens), ("e", ones), ("x", x)))),
        ];
    }

    /// <summary>
    /// Subtracting two-digit numbers (specs/095 FR-003): jumps back on a number line. The tens go first, down to <c>low</c>, and then
    /// the ones; when there are too few of them, by way of the whole <c>ten</c> below. On the last step only, what is left, <c>x</c>.
    /// The app computes nothing.
    /// </summary>
    private static List<Raw> JumpsBack(int a, int b)
    {
        var (low, ones, down, x) = (TwoDigitDifference.WithoutTens(a, b), b % 10, a % 10, TwoDigitDifference.Answer(a, b));
        var tens = new Raw(false, V(("low", low)), new StepText("explain.twoDiff.tens", V(("a", a), ("n", b - ones), ("m", low))));
        if (TwoDigitDifference.Missing(a, b) is not (> 0 and var rest) || down == 0)
        {
            return [tens, new(true, V(("low", low), ("x", x)), new StepText("explain.twoDiff.solved", V(("m", low), ("n", ones), ("x", x))))];
        }

        return
        [
            tens,
            new(false, V(("low", low), ("ten", low - down)), new StepText("explain.twoDiff.toTen", V(("e", ones), ("m", low), ("n", down), ("t", low - down)))),
            new(true, V(("low", low), ("ten", low - down), ("x", x)), new StepText("explain.twoDiff.solvedFromTen", V(("t", low - down), ("n", rest), ("x", x)))),
        ];
    }

    /// <summary>
    /// Multiplying two-digit numbers (specs/096 FR-003): a rectangle <c>a</c> long and <c>b</c> high, split where the tens of <c>a</c>
    /// end. The <c>tens</c> are multiplied first, then the <c>ones</c>, and on the last step only, the two together, <c>x</c>. The app
    /// computes nothing.
    /// </summary>
    private static List<Raw> SplitRectangle(int a, int b)
    {
        var (tens, ones, x) = (TwoDigitProduct.Tens(a, b), TwoDigitProduct.Ones(a, b), TwoDigitProduct.Answer(a, b));
        return
        [
            new(false, V(("tens", tens)), new StepText("explain.twoProd.tens", V(("m", a - (a % 10)), ("b", b), ("t", tens)))),
            new(false, V(("tens", tens), ("ones", ones)), new StepText("explain.twoProd.ones", V(("m", a % 10), ("b", b), ("e", ones)))),
            new(true, V(("tens", tens), ("ones", ones), ("x", x)), new StepText("explain.twoProd.solved", V(("t", tens), ("e", ones), ("x", x)))),
        ];
    }

    /// <summary>
    /// Division with a remainder (specs/097 FR-003): a bar as long as <c>a</c>. Then as many groups of <c>b</c> as there is room for,
    /// <c>groups</c>, which take <c>used</c>; and on the last step only, what is left over, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> RemainderBar(int a, int b)
    {
        var (groups, used, x) = (DivisionRemainder.Times(a, b), DivisionRemainder.Used(a, b), DivisionRemainder.Answer(a, b));
        return
        [
            new(false, V(("a", a), ("b", b)), new StepText("explain.remainder.start", V(("a", a), ("b", b)))),
            new(false, V(("a", a), ("b", b), ("groups", groups), ("used", used)), new StepText("explain.remainder.groups", V(("n", groups), ("b", b), ("u", used), ("m", used + b)))),
            new(true, V(("a", a), ("b", b), ("groups", groups), ("used", used), ("x", x)), new StepText("explain.remainder.solved", V(("a", a), ("u", used), ("x", x)))),
        ];
    }

    /// <summary>
    /// Dividing larger numbers (specs/098 FR-003): a rectangle <c>b</c> high that holds <c>a</c>, split in two parts that <c>b</c> goes
    /// into, <c>large</c> and <c>small</c>. Then how long the first is, <c>tens</c>, and the second, <c>ones</c>; and on the last step
    /// only, the two together, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> SplitQuotient(int a, int b)
    {
        var (tens, ones, x) = (TwoDigitQuotient.Tens(a, b), TwoDigitQuotient.Ones(a, b), TwoDigitQuotient.Answer(a, b));
        (string, object)[] parts = [("large", tens * b), ("small", ones * b)];
        return
        [
            new(false, V(parts), new StepText("explain.twoQuot.split", V(("a", a), ("m", tens * b), ("n", ones * b), ("b", b)))),
            new(false, V([.. parts, ("tens", tens)]), new StepText("explain.twoQuot.tens", V(("m", tens * b), ("b", b), ("t", tens)))),
            new(false, V([.. parts, ("tens", tens), ("ones", ones)]), new StepText("explain.twoQuot.ones", V(("m", ones * b), ("b", b), ("e", ones)))),
            new(true, V([.. parts, ("tens", tens), ("ones", ones), ("x", x)]), new StepText("explain.twoQuot.solved", V(("t", tens), ("e", ones), ("x", x)))),
        ];
    }

    /// <summary>
    /// Sides of similar triangles (specs/099 FR-003): the two sides that match; how many <c>times</c> as long the one is; and on the last
    /// step only, the side asked for, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> SimilarPair(int a, int b, int c)
    {
        var (grows, times, x) = (c > a, SimilarTriangles.Times(a, c), SimilarTriangles.Answer(a, b, c)!.Value);
        var way = grows ? "Up" : "Down";
        (string, object)[] sides = [("a", a), ("b", b), ("c", c)];
        return
        [
            new(false, V(sides), new StepText("explain.similar.pair", V(("a", a), ("c", c)))),
            new(false, V([.. sides, ("times", times)]), new StepText($"explain.similar.times{way}", V(("a", a), ("c", c), ("k", times)))),
            new(true, V([.. sides, ("times", times), ("x", x)]), new StepText($"explain.similar.solved{way}", V(("b", b), ("k", times), ("x", x)))),
        ];
    }

    /// <summary>
    /// Multiplying two two-digit numbers (specs/100 FR-003): a rectangle split into tens and ones both ways, <c>across</c> and <c>down</c>. The <c>upper</c> two parts
    /// are the tens of <c>b</c> times each part of <c>a</c>, the <c>lower</c> two its ones; and on the last step only, all four together,
    /// <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> FourParts(int a, int b)
    {
        var (m, n, k, l) = LongProduct.Split(a, b);
        var (p, q, r, s, x) = (m * k, n * k, m * l, n * l, a * b);
        (string, object) upper = ("upper", new[] { p, q }), lower = ("lower", new[] { r, s });
        (string, object)[] split = [("across", new[] { m, n }), ("down", new[] { k, l })];
        return
        [
            new(false, V(split), new StepText("explain.longProd.split", V(("a", a), ("m", m), ("n", n), ("b", b), ("k", k), ("l", l)))),
            new(false, V([.. split, upper]), new StepText("explain.longProd.tens", V(("m", m), ("n", n), ("k", k), ("p", p), ("q", q), ("b", b)))),
            new(false, V([.. split, upper, lower]), new StepText("explain.longProd.ones", V(("m", m), ("n", n), ("l", l), ("r", r), ("s", s), ("b", b)))),
            new(true, V([.. split, upper, lower, ("x", x)]), new StepText("explain.longProd.solved", V(("p", p), ("q", q), ("r", r), ("s", s), ("x", x)))),
        ];
    }

    /// <summary>
    /// Expected numbers (specs/101 FR-003): the draws in as many equal <c>parts</c> as there are balls, with one <c>marked</c> for each
    /// red ball; then how many draws a part is, <c>each</c>; and on the last step only, the marked ones together, <c>x</c>. The app
    /// computes nothing.
    /// </summary>
    private static List<Raw> DrawsBar(int a, int b, int c)
    {
        var (parts, each, x) = (a + b, ExpectedCount.Each(a, b, c), ExpectedCount.Answer(a, b, c));
        (string, object)[] bar = [("parts", parts), ("marked", a)];
        return
        [
            new(false, V(bar), new StepText("explain.expect.share", V(("a", a), ("n", parts), ("c", c)))),
            new(false, V([.. bar, ("each", each)]), new StepText("explain.expect.part", V(("c", c), ("n", parts), ("k", each)))),
            new(true, V([.. bar, ("each", each), ("x", x)]), new StepText("explain.expect.solved", V(("a", a), ("k", each), ("x", x)))),
        ];
    }

    /// <summary>
    /// The angles of a polygon (specs/102 FR-003): its <c>sides</c>, and how many <c>triangles</c> the lines from one corner make; then,
    /// unless it is the answer, what all the angles make, <c>altogether</c>; and on the last step only, the answer, <c>x</c>. The app
    /// draws the polygon and computes no answer.
    /// </summary>
    private static List<Raw> PolygonFan(int a, int b)
    {
        var (t, s, x) = (PolygonAngles.Triangles(a), PolygonAngles.Sum(a), PolygonAngles.Answer(a, b));
        (string, object)[] fan = [("sides", a), ("triangles", t)];
        var split = new Raw(false, V(fan), new StepText(t == 2 ? "explain.poly.splitOne" : "explain.poly.split", V(("a", a), ("t", t))));
        if (b == PolygonAngles.AskSum)
        {
            return [split, new(true, V([.. fan, ("x", x)]), new StepText("explain.poly.solvedSum", V(("t", t), ("x", x))))];
        }

        return
        [
            split,
            new(false, V([.. fan, ("altogether", s)]), new StepText("explain.poly.sum", V(("t", t), ("s", s)))),
            b == PolygonAngles.AskEach
                ? new(true, V([.. fan, ("altogether", s), ("x", x)]), new StepText("explain.poly.solvedEach", V(("a", a), ("s", s), ("x", x))))
                : new(true, V([.. fan, ("altogether", s), ("x", x)]), new StepText("explain.poly.solvedLast", V(("b", b), ("s", s), ("x", x)))),
        ];
    }

    /// <summary>
    /// A speed in another unit (specs/103 FR-003): how far in one second and in one hour. The <c>seconds</c> of an hour, and how many
    /// <c>metres</c> it is in an hour; and on the last step only, the speed asked for, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> SpeedTable(int a, int b)
    {
        const int Seconds = SpeedUnit.Seconds;
        var (m, x) = (MapScale.Spaced(SpeedUnit.Metres(a, b)), DecimalText.OfHundredths(SpeedUnit.Answer(a, b)));
        (string, object) seconds = ("seconds", Seconds), metres = ("metres", m);
        return b == SpeedUnit.ToMetres
            ?
            [
                new(false, V(metres), new StepText("explain.speedUnit.metres", V(("a", a), ("m", m)))),
                new(false, V(metres, seconds), new StepText("explain.speedUnit.hour", V(("s", Seconds)))),
                new(true, V(metres, seconds, ("x", x)), new StepText("explain.speedUnit.solvedMetres", V(("m", m), ("s", Seconds), ("x", x)))),
            ]
            :
            [
                new(false, V(seconds), new StepText("explain.speedUnit.hour", V(("s", Seconds)))),
                new(false, V(seconds, metres), new StepText("explain.speedUnit.far", V(("a", a), ("s", Seconds), ("m", m)))),
                new(true, V(seconds, metres, ("x", x)), new StepText("explain.speedUnit.solvedKilometres", V(("m", m), ("x", x)))),
            ];
    }

    /// <summary>
    /// Where a line crosses the x-axis (specs/104 FR-003): the line's slope <c>a</c> and constant <c>b</c>, with 0 put in for y; then what
    /// the term with x is, <c>right</c>; and on the last step only, <c>x</c>. The app draws the line and computes no answer.
    /// </summary>
    private static List<Raw> LineAxes(int a, int b)
    {
        var (right, x) = (-b, LineZero.Answer(a, b));
        (string, object)[] line = [("a", a), ("b", b)];
        return
        [
            new(false, V(line), new StepText("explain.lineZero.start", V(("e", LineZero.Written(a, b))))),
            new(false, V([.. line, ("right", right)]), new StepText(b < 0 ? "explain.lineZero.add" : "explain.lineZero.take", V(("n", Math.Abs(b)), ("t", LineZero.Term(a)), ("r", right)))),
            new(true, V([.. line, ("right", right), ("x", x)]), new StepText("explain.lineZero.solved", V(("a", a), ("x", x)))),
        ];
    }

    /// <summary>
    /// An area in another unit (specs/106 FR-003): a square of the larger unit, its side in the smaller one, <c>side</c>; how many of the
    /// smaller squares fill it, <c>squares</c>; and on the last step only, the area asked for, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> AreaGrid(int a, int b, int c)
    {
        var down = b > c;
        var (side, squares, x) = (LengthUnits.Factor(b, c), AreaUnits.Squares(b, c), AreaUnits.Answer(a, b, c));
        var (big, small) = (LengthUnits.Symbol(Math.Max(b, c)), LengthUnits.Symbol(Math.Min(b, c)));
        var n = AreaUnits.Written(squares);
        return
        [
            new(false, V(("side", side)), new StepText("explain.areaUnit.start", V(("big", big), ("small", small), ("f", side)))),
            new(false, V(("side", side), ("squares", squares)), new StepText("explain.areaUnit.fill", V(("big", big), ("small", small), ("f", side), ("n", n)))),
            new(true, V(("side", side), ("squares", squares), ("x", x)), new StepText(down ? "explain.areaUnit.times" : "explain.areaUnit.divided",
                V(("big", big), ("small", small), ("n", n), ("a", AreaUnits.Written(a)), ("x", AreaUnits.Written(x))))),
        ];
    }

    /// <summary>
    /// The volume of a pyramid (specs/107 FR-003): the area it stands on, <c>base</c>; the volume of the box around it, <c>box</c>; and on
    /// the last step only, a third of that, <c>x</c>. The app computes nothing.
    /// </summary>
    private static List<Raw> PyramidBox(int a, int b, int c)
    {
        var (floor, box, x) = (Pyramid.Base(a, b), Pyramid.Box(a, b, c), Pyramid.Answer(a, b, c));
        return
        [
            new(false, V(("base", floor)), new StepText("explain.pyramid.base", V(("a", a), ("b", b), ("g", floor)))),
            new(false, V(("base", floor), ("box", box)), new StepText("explain.pyramid.box", V(("g", floor), ("c", c), ("p", box)))),
            new(true, V(("base", floor), ("box", box), ("x", x)), new StepText("explain.pyramid.solved", V(("p", box), ("x", x)))),
        ];
    }

    /// <summary>
    /// The circumference of a circle (specs/076 FR-003): the circle with its <c>diameter</c>, or its <c>radius</c> and then its
    /// diameter; then the circumference straightened to a line, which three diameters, <c>three</c>, do not quite fill; then, on
    /// the last step only, the circumference <c>x</c>. The app draws the figure from these and computes nothing.
    /// </summary>
    private static List<Raw> CircleUnroll(int a, int b)
    {
        var d = CircleCircumference.Across(a, b);
        var x = DecimalText.OfHundredths(CircleCircumference.Answer(a, b));
        var radius = b == CircleCircumference.Radius;
        (string, object)[] known = radius ? [("radius", a), ("diameter", d)] : [("diameter", d)];
        List<Raw> steps = radius
            ? [
                new(false, V(("radius", a)), new StepText("explain.circumference.startRadius", V(("a", a)))),
                new(false, V(known), new StepText("explain.circumference.diameter", V(("a", a), ("d", d)))),
            ]
            : [new(false, V(known), new StepText("explain.circumference.startDiameter", V(("a", a))))];
        return
        [
            .. steps,
            new(false, V([.. known, ("three", 3 * d)]), new StepText("explain.circumference.unroll", V(("d", d), ("n", 3 * d)))),
            new(true, V([.. known, ("three", 3 * d), ("x", x)]), new StepText("explain.circumference.solved", V(("d", d), ("x", x)))),
        ];
    }

    /// <summary>
    /// Putting a number in an expression (specs/051 FR-003): the expression with <c>x</c> swapped for its value, <c>a · c + b</c>,
    /// from <c>coefficient</c>, <c>constant</c>, and <c>value</c>; then the product worked first, <c>product</c>; then, on the
    /// last step only, the sum, the answer <c>x</c>. The app writes the lines from these and computes nothing.
    /// </summary>
    private static List<Raw> SubstituteSteps(int a, int b, int c)
    {
        var product = Substitution.Product(a, c);
        var x = Substitution.Answer(a, b, c);
        var expression = new[] { ("coefficient", (object)a), ("constant", b), ("value", c) };
        return
        [
            new(false, V(expression), new StepText("explain.substitution.swap", V(("a", a), ("b", b), ("c", c)))),
            new(false, V([.. expression, ("product", product)]), new StepText("explain.substitution.times", V(("a", a), ("c", c), ("p", product)))),
            new(true, V([.. expression, ("product", product), ("x", x)]), new StepText("explain.substitution.solved", V(("p", product), ("b", b), ("c", c), ("x", x)))),
        ];
    }

    /// <summary>
    /// Angles (specs/032 FR-003): the figure, <c>kind</c>, with the angles given, <c>angles</c>, and what all its angles make,
    /// <c>full</c>; then, but on a line, the angles given added, <c>sum</c>; then, on the last step only, the missing angle,
    /// <c>x</c>. The app draws the figure from these and computes nothing.
    /// </summary>
    private static List<Raw> AngleFigure(int a, int b, int kind)
    {
        var total = Angles.Total(kind);
        var line = kind == Angles.Line;
        int[] given = line ? [a] : [a, b];
        var known = line ? a : a + b;
        var x = Angles.Answer(a, b, kind);
        var opening = kind switch
        {
            Angles.Line => "explain.angleFigure.line",
            Angles.Triangle => "explain.angleFigure.triangle",
            _ => "explain.angleFigure.point",
        };
        var steps = new List<Raw>
        {
            new(false, V(("kind", kind), ("angles", given), ("full", total)), new StepText(opening, V(("total", total)))),
        };
        if (!line)
        {
            steps.Add(new(false, V(("kind", kind), ("angles", given), ("full", total), ("sum", known)), new StepText("explain.angleFigure.sum", V(("a", a), ("b", b), ("s", known)))));
        }

        steps.Add(new(true, V(("kind", kind), ("angles", given), ("full", total), ("sum", known), ("x", x)), new StepText("explain.angleFigure.solved", V(("total", total), ("s", known), ("x", x)))));
        return steps;
    }

    /// <summary>
    /// Units of length (specs/028 FR-003): the ladder km, m, dm, cm, mm with the unit asked from (<c>from</c>, <c>b</c>) and
    /// the one asked for (<c>to</c>, <c>c</c>), then the factor between them and which way, then, on the last step only, the
    /// length in the new unit, <c>x</c>. The texts name the units by their symbols. Units of volume (specs/030) climb the
    /// same ladder from l to ml, under their own symbols, and units of mass (specs/031) the ladder t, kg, hg, g.
    /// </summary>
    private static List<Raw> UnitLadder(int a, int b, int c, IReadOnlyList<int> ladder, Func<int, string> symbol)
    {
        var units = ladder.ToArray();
        // The size of each step on the ladder, from the top, so the app computes nothing (PR 111 review).
        var edges = units.Zip(units.Skip(1), (unit, next) => unit / next).ToArray();
        var factor = LengthUnits.Factor(b, c);
        var down = b > c;
        var x = LengthUnits.Answer(a, b, c);
        var (from, to) = (symbol(b), symbol(c));
        return
        [
            new(false, V(("units", units), ("edges", edges), ("from", b), ("to", c)), new StepText("explain.unitLadder.find", V(("from", from), ("to", to)))),
            new(false, V(("units", units), ("edges", edges), ("from", b), ("to", c), ("factor", factor)), new StepText(down ? "explain.unitLadder.down" : "explain.unitLadder.up", V(("from", from), ("to", to), ("factor", factor)))),
            new(true, V(("units", units), ("edges", edges), ("from", b), ("to", c), ("factor", factor), ("x", x)), new StepText(down ? "explain.unitLadder.times" : "explain.unitLadder.divided", V(("a", a), ("from", from), ("to", to), ("factor", factor), ("x", x)))),
        ];
    }

    /// <summary>
    /// Place value (specs/027 FR-003): the digits of <c>a</c> in a table of places, thousands to ones, then the column the
    /// digit asked stands in, then, on the last step only, what it is worth, <c>x</c>. <c>places</c> is the table's
    /// columns, from the greatest, and <c>digits</c> the digits in them; <c>place</c> is the column marked.
    /// </summary>
    private static List<Raw> PlaceTable(int a, int b)
    {
        var digit = PlaceValue.Digit(a, b);
        var width = a.ToString(CultureInfo.InvariantCulture).Length;
        var places = Enumerable.Range(0, width).Select(i => (int)Math.Pow(10, width - 1 - i)).ToArray();
        var digits = places.Select(p => a / p % 10).ToArray();
        var x = PlaceValue.Answer(a, b);
        return
        [
            new(false, V(("places", places), ("digits", digits), ("digit", digit)), new StepText("explain.placeTable.columns", V(("a", a)))),
            new(false, V(("places", places), ("digits", digits), ("digit", digit), ("place", b)), new StepText("explain.placeTable.column", V(("digit", digit), ("place", b)))),
            new(true, V(("places", places), ("digits", digits), ("digit", digit), ("place", b), ("x", x)), new StepText("explain.placeTable.worth", V(("digit", digit), ("place", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// Rounding (specs/026 FR-003): the two multiples of the place that <c>a</c> lies between, then the number halfway
    /// between them, then the nearer one, the answer <c>x</c>, on the last step only. The line is drawn from <c>lower</c> to
    /// <c>upper</c> with <c>a</c> on it, so the learner sees which side of halfway it is.
    /// </summary>
    private static List<Raw> RoundingLine(int a, int place)
    {
        var (lower, upper, half) = (Rounding.Lower(a, place), Rounding.Upper(a, place), Rounding.Half(a, place));
        var x = Rounding.Round(a, place);
        var closing = a == half ? "explain.roundingLine.halfUp" : x == upper ? "explain.roundingLine.up" : "explain.roundingLine.down";
        return
        [
            new(false, V(("lower", lower), ("upper", upper)), new StepText("explain.roundingLine.between", V(("a", a), ("lower", lower), ("upper", upper)))),
            new(false, V(("lower", lower), ("upper", upper), ("half", half)), new StepText("explain.roundingLine.half", V(("half", half)))),
            new(true, V(("lower", lower), ("upper", upper), ("half", half), ("x", x)), new StepText(closing, V(("a", a), ("x", x), ("place", place)))),
        ];
    }

    /// <summary>
    /// A decimal to round, on the same line (specs/069 FR-003). The two neighbours and the answer have as many decimals as the
    /// place, so 2.96 lies between 2.9 and 3.0, and halfway has one more.
    /// </summary>
    private static List<Raw> DecimalRoundingLine(int a, int b)
    {
        var kept = DecimalRounding.Kept(b);
        string At(int n) => DecimalText.OfHundredths(n, kept);
        var (number, lower, upper, half) = (DecimalText.OfHundredths(a), At(DecimalRounding.Lower(a, b)), At(DecimalRounding.Upper(a, b)), DecimalText.OfHundredths(DecimalRounding.Half(a, b), kept + 1));
        var x = At(DecimalRounding.Answer(a, b));
        var closing = a == DecimalRounding.Half(a, b) ? "halfUp" : x == upper ? "up" : "down";
        return
        [
            new(false, V(("lower", lower), ("upper", upper)), new StepText("explain.roundingLine.between", V(("a", number), ("lower", lower), ("upper", upper)))),
            new(false, V(("lower", lower), ("upper", upper), ("half", half)), new StepText("explain.roundingLine.half", V(("half", half)))),
            new(true, V(("lower", lower), ("upper", upper), ("half", half), ("x", x)), new StepText($"explain.roundingLine.{closing}", V(("a", number), ("x", x)))),
        ];
    }

    /// <summary>
    /// Common factors and multiples (specs/025 FR-003): the list for <c>a</c>, then the list for <c>b</c> under it, then
    /// the numbers in both marked, with the greatest or least of them, the answer <c>x</c>, on the last step only. The
    /// lists of multiples run to <c>a · b</c>, so they reach the answer without singling it out.
    /// </summary>
    private static List<Raw> CommonLists(string form, int a, int b)
    {
        var lists = CommonFactors.Lists(form, a, b);
        var x = CommonFactors.Answer(form, a, b);
        var factors = form == QuestionForms.CommonFactor;
        var solved = V(("of", new[] { a, b }), ("lists", lists), ("common", CommonFactors.Common(form, a, b)), ("x", x));
        return
        [
            new(false, V(("of", new[] { a }), ("lists", lists[..1])), new StepText(factors ? "explain.commonLists.factorsOf" : "explain.commonLists.multiplesOf", V(("n", a)))),
            new(false, V(("of", new[] { a, b }), ("lists", lists)), new StepText(factors ? "explain.commonLists.factorsThen" : "explain.commonLists.multiplesThen", V(("n", b)))),
            new(true, solved, new StepText(factors ? "explain.commonLists.greatestFactor" : "explain.commonLists.leastMultiple", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>a · b</c> with a negative factor (specs/021 FR-003): the products of 2, 1, and 0 that the learner knows, then the
    /// rows on past 0, each changing by the same amount, then the row asked about with its product. The asked row comes on
    /// the last step only, since its product is the answer.
    /// </summary>
    private static List<Raw> SignPattern(int a, int b)
    {
        var rows = SignedArithmetic.Pattern(a, b);
        var change = SignedArithmetic.PatternChange(a, b);
        var x = a * b;
        Dictionary<string, object> Rows(int[][] shown, string mark) => V(("rows", shown), ("mark", mark));
        var solved = Rows(rows, "pattern");
        solved["x"] = x;
        return
        [
            new(false, Rows(rows[..3], "known"), new StepText(a < 0 ? "explain.signPattern.showFirst" : "explain.signPattern.showSecond", V(("a", a), ("b", b)))),
            new(false, Rows(rows[..^1], "pattern"), new StepText(change < 0 ? "explain.signPattern.smaller" : "explain.signPattern.larger", V(("n", Math.Abs(change))))),
            new(true, solved, new StepText("explain.signPattern.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>a : b</c> with a negative number (specs/021 FR-003): the table of signs and the question as a product, then the
    /// sign the answer must have marked in the table, then the answer. The sign is no answer on its own.
    /// </summary>
    private static List<Raw> SignRule(int a, int b)
    {
        var x = a / b;
        static string Sign(int n) => n < 0 ? "negative" : "positive";
        var marked = V(("mark", "cell"), ("answer", Sign(x)), ("divisor", Sign(b)));
        var solved = new Dictionary<string, object>(marked, StringComparer.Ordinal) { ["x"] = x };
        return
        [
            new(false, V(("mark", "none")), new StepText("explain.signRule.show", V(("a", a), ("b", b)))),
            new(false, marked, new StepText(x < 0 ? "explain.signRule.negative" : "explain.signRule.positive", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.signRule.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>ax + c = b</c> with negative numbers (specs/023 FR-003): the equation, then the same operation on both sides,
    /// written beside the line it is done to, until <c>x</c> stands alone. Each line is <c>[a, c, b]</c> for <c>ax + c = b</c>;
    /// <c>ops</c> and <c>by</c> name the operation done to each line but the last. The line with <c>x</c> alone comes on the
    /// last step only, since it is the answer.
    /// </summary>
    private static List<Raw> InverseSteps(int a, int c, int b)
    {
        var x = SignedEquation.Solve(a, c, b);
        var rest = b - c;
        var rows = new List<int[]> { new[] { a, c, b } };
        var ops = new List<string>();
        var by = new List<int>();
        Dictionary<string, object> Lines(bool solved)
        {
            var visual = V(("rows", rows.Select(r => r.ToArray()).ToArray()), ("ops", ops.ToArray()), ("by", by.ToArray()));
            if (solved)
            {
                visual["x"] = x;
            }

            return visual;
        }

        var steps = new List<Raw>();
        var first = c > 0 ? "explain.inverseSteps.showSubtract" : c < 0 ? "explain.inverseSteps.showAdd" : "explain.inverseSteps.showDivide";
        steps.Add(new(false, Lines(false), new StepText(first, V(("a", a), ("b", b), ("c", c), ("n", Math.Abs(c))))));
        if (c != 0)
        {
            ops.Add(c > 0 ? "subtract" : "add");
            by.Add(Math.Abs(c));
            rows.Add([a, 0, rest]);
            var solved = a == 1;
            var code = solved ? (c > 0 ? "explain.inverseSteps.solvedSubtract" : "explain.inverseSteps.solvedAdd") : c > 0 ? "explain.inverseSteps.subtracted" : "explain.inverseSteps.added";
            var values = V(("a", a), ("n", Math.Abs(c)));
            if (solved)
            {
                values["x"] = x;
            }

            steps.Add(new(solved, Lines(solved), new StepText(code, values)));
        }

        if (a != 1)
        {
            ops.Add("divide");
            by.Add(a);
            rows.Add([1, 0, x]);
            steps.Add(new(true, Lines(true), new StepText("explain.inverseSteps.solvedDivide", V(("a", a), ("r", rest), ("x", x)))));
        }

        return steps;
    }

    private static Dictionary<string, object> V(params (string Key, object Value)[] pairs) => pairs.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);

    private static List<Raw> GroupsHelp(int a, int b)
    {
        return
        [
            new(false, V(("countedFirst", 0), ("countedSecond", 0)), new StepText("explain.groups.show", V(("a", a), ("b", b)))),
            new(false, V(("countedFirst", a), ("countedSecond", 0)), new StepText("explain.groups.countFirst", V(("a", a)))),
            new(false, V(("countedFirst", a), ("countedSecond", b)), new StepText("explain.groups.countSecond", V(("b", b)))),
            new(true, V(("countedFirst", a), ("countedSecond", b), ("countedAll", a + b)), new StepText("explain.groups.countAll", V(("a", a), ("b", b), ("sum", a + b)))),
        ];
    }

    private static List<Raw> GroupsExplanation(int a, int b)
    {
        return
        [
            new(false, V(("combined", false)), new StepText("explain.groups.twoGroups", V(("a", a), ("b", b)))),
            new(false, V(("combined", true)), new StepText("explain.groups.combine", V(("a", a), ("b", b)))),
            new(true, V(("combined", true), ("countedAll", a + b)), new StepText("explain.groups.total", V(("a", a), ("b", b), ("sum", a + b)))),
        ];
    }

    /// <summary>
    /// <c>x + a = b</c> on a balance (specs/009 FR-004): the level scale, then the <c>a</c> weights to take off both
    /// pans marked, then <c>x</c> alone against <c>b − a</c>. Only the last step carries <c>x</c>.
    /// </summary>
    private static List<Raw> Balance(int a, int b)
    {
        var x = b - a;
        return
        [
            new(false, V(("left", a), ("right", b), ("marked", 0)), new StepText("explain.balance.show", V(("a", a), ("b", b)))),
            new(false, V(("left", a), ("right", b), ("marked", a)), new StepText("explain.balance.takeAway", V(("a", a)))),
            new(true, V(("left", 0), ("right", x), ("marked", 0), ("x", x)), new StepText("explain.balance.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>ax = b</c> on a balance (specs/010 FR-003): the boxes and the weights, then the first round of sharing (one
    /// weight to each of the <c>a</c> groups, so the learner sees how the sharing goes; PR 64 review), then one box
    /// against one group of <c>x</c>. Only the last step carries <c>x</c>. When one round would share every weight
    /// (<c>x = 1</c>), the middle step only marks the empty groups, as that round would show the answer (PR 65 review).
    /// </summary>
    private static List<Raw> Sharing(int a, int b)
    {
        var x = b / a;
        var middle = x > 1
            ? new Raw(false, V(("each", 1), ("loose", b - a), ("kept", false), ("groups", true)), new StepText("explain.sharing.share", V(("a", a), ("b", b))))
            : new Raw(false, V(("each", 0), ("loose", b), ("kept", false), ("groups", true)), new StepText("explain.sharing.makeGroups", V(("a", a), ("b", b))));
        return
        [
            new(false, V(("each", 0), ("loose", b), ("kept", false), ("groups", false)), new StepText("explain.sharing.show", V(("a", a), ("b", b)))),
            middle,
            new(true, V(("each", x), ("loose", 0), ("kept", true), ("groups", true), ("x", x)), new StepText("explain.sharing.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>ax + c = b</c> on a balance (specs/011 FR-004): the boxes and the loose weights against <c>b</c>, then <c>c</c>
    /// taken off both pans so the boxes stand alone, then the first round of sharing, then one box against one group of
    /// <c>x</c>. Only the last step carries <c>x</c>. When one round would share every weight (<c>x = 1</c>), the third
    /// step only marks the empty groups, as that round would show the answer (PR 65 review).
    /// </summary>
    private static List<Raw> TwoStep(int a, int c, int b)
    {
        var rest = b - c;
        var x = rest / a;
        var share = x > 1
            ? new Raw(false, V(("left", 0), ("right", rest), ("each", 1), ("loose", rest - a), ("kept", false), ("groups", true)), new StepText("explain.twoStep.share", V(("a", a), ("rest", rest))))
            : new Raw(false, V(("left", 0), ("right", rest), ("each", 0), ("loose", rest), ("kept", false), ("groups", true)), new StepText("explain.twoStep.makeGroups", V(("a", a), ("rest", rest))));
        return
        [
            new(false, V(("left", c), ("right", b), ("each", 0), ("loose", b), ("kept", false), ("groups", false)), new StepText("explain.twoStep.show", V(("a", a), ("b", b), ("c", c)))),
            new(false, V(("left", 0), ("right", rest), ("each", 0), ("loose", rest), ("kept", false), ("groups", false)), new StepText("explain.twoStep.takeAway", V(("a", a), ("c", c), ("rest", rest)))),
            share,
            new(true, V(("left", 0), ("right", rest), ("each", x), ("loose", 0), ("kept", true), ("groups", true), ("x", x)), new StepText("explain.twoStep.solved", V(("a", a), ("b", b), ("c", c), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>ax + c = dx + b</c> on a balance (specs/012 FR-004): both pans, then <c>d</c> boxes taken off both pans, then
    /// <c>c</c> weights taken off both pans so the boxes stand alone on the left, then the first round of sharing into
    /// <c>a − d</c> groups, then one box against one group of <c>x</c>. Only the last step carries <c>x</c>. When one round
    /// would share every weight (<c>x = 1</c>), the fourth step only marks the empty groups, as in spec 011. Every step
    /// names the <c>boxes</c> that stay, <c>a − d</c>, which is also the number of groups. One box on the right has its
    /// own texts, so no learner reads "1 boxes".
    /// </summary>
    private static List<Raw> BothSides(int a, int c, int d, int b)
    {
        var boxes = a - d;
        var rest = b - c;
        var x = rest / boxes;
        var sides = (a * x) + c;
        var share = x > 1
            ? new Raw(false, V(("boxes", boxes), ("leftBoxes", boxes), ("rightBoxes", 0), ("left", 0), ("right", rest), ("each", 1), ("loose", rest - boxes), ("kept", false), ("groups", true)), new StepText("explain.bothSides.share", V(("boxes", boxes), ("rest", rest))))
            : new Raw(false, V(("boxes", boxes), ("leftBoxes", boxes), ("rightBoxes", 0), ("left", 0), ("right", rest), ("each", 0), ("loose", rest), ("kept", false), ("groups", true)), new StepText("explain.bothSides.makeGroups", V(("boxes", boxes), ("rest", rest))));
        return
        [
            new(false, V(("boxes", boxes), ("leftBoxes", a), ("rightBoxes", d), ("left", c), ("right", b), ("each", 0), ("loose", b), ("kept", false), ("groups", false)), new StepText(d == 1 ? "explain.bothSides.showOne" : "explain.bothSides.show", V(("a", a), ("b", b), ("c", c), ("d", d)))),
            new(false, V(("boxes", boxes), ("leftBoxes", boxes), ("rightBoxes", 0), ("left", c), ("right", b), ("each", 0), ("loose", b), ("kept", false), ("groups", false)), new StepText(d == 1 ? "explain.bothSides.takeBoxesOne" : "explain.bothSides.takeBoxes", V(("b", b), ("c", c), ("d", d), ("boxes", boxes)))),
            new(false, V(("boxes", boxes), ("leftBoxes", boxes), ("rightBoxes", 0), ("left", 0), ("right", rest), ("each", 0), ("loose", rest), ("kept", false), ("groups", false)), new StepText("explain.bothSides.takeAway", V(("c", c), ("boxes", boxes), ("rest", rest)))),
            share,
            new(true, V(("boxes", boxes), ("leftBoxes", boxes), ("rightBoxes", 0), ("left", 0), ("right", rest), ("each", x), ("loose", 0), ("kept", true), ("groups", true), ("x", x)), new StepText("explain.bothSides.solved", V(("a", a), ("b", b), ("c", c), ("d", d), ("x", x), ("sides", sides)))),
        ];
    }

    /// <summary>
    /// <c>a + ? = 10</c> on a ten-frame (specs/014 FR-002): <c>a</c> filled spaces and the empty ones, then each empty
    /// space filled in the second colour, then the missing part named. Only the last step names it; the drawn frame can
    /// be counted, as the groups can (specs/002). A full frame has nothing to fill, so it has no filling step.
    /// </summary>
    private static List<Raw> TenFrame(int a, int b)
    {
        var missing = b - a;
        string[] Frame(int filled) => Enumerable.Range(0, b).Select(i => i < a ? "a" : i < a + filled ? "b" : "empty").ToArray();
        var steps = new List<Raw>
        {
            new(false, V(("frame", Frame(0))), new StepText("explain.tenFrame.show", V(("a", a), ("b", b)))),
        };
        if (missing > 0)
        {
            steps.Add(new(false, V(("frame", Frame(missing))), new StepText("explain.tenFrame.fill", V(("a", a), ("b", b)))));
        }

        steps.Add(new(true, V(("frame", Frame(missing)), ("x", missing)), new StepText("explain.tenFrame.solved", V(("a", a), ("b", b), ("x", missing)))));
        return steps;
    }

    private static bool OnLine(int a, int b, int x) => b != 0 && NumberLineExplorer.Supports(a) && NumberLineExplorer.Supports(x);

    /// <summary>
    /// <c>a + b</c> or <c>a − b</c> on a number line (specs/015 FR-002): the start, then one step at a time in the right
    /// direction, then the number the steps land on. Only the last step names it; the drawn steps can be counted, as the
    /// groups can (specs/002). When <c>b</c> is negative, the middle step says which way to go and why.
    /// </summary>
    private static List<Raw> NumberLine(int a, int b, int x, bool difference)
    {
        var steps = Math.Abs(x - a);
        var direction = x < a ? "left" : "right";
        var stops = Enumerable.Range(0, steps + 1).Select(i => x < a ? a - i : a + i).ToArray();
        var walk = (difference, b < 0) switch
        {
            (false, false) => "explain.numberLine.plus",
            (true, false) => "explain.numberLine.minus",
            (false, true) => "explain.numberLine.plusNegative",
            (true, true) => "explain.numberLine.minusNegative",
        };
        return
        [
            new(false, V(("stops", stops[..1])), new StepText("explain.numberLine.show", V(("a", a)))),
            new(false, V(("stops", stops), ("direction", direction)), new StepText(walk, V(("b", b), ("n", steps)))),
            new(true, V(("stops", stops), ("direction", direction), ("x", x)), new StepText(difference ? "explain.numberLine.solvedDifference" : "explain.numberLine.solvedSum", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    private static bool Proper(int a, int b) => FractionFigure.Supports(b) && a >= 1 && a < b;

    /// <summary>
    /// <c>a/b ± c/d</c> (specs/022 FR-003): two bars whose parts differ in size, then both cut into the common number of
    /// parts, then one bar with the second fraction's parts added or crossed out, and the result. The cut bars give both
    /// fractions over the common denominator; only the last step names the result.
    /// </summary>
    private static List<Raw> CommonParts(int a, int b, int c, int d, bool difference)
    {
        var (parts, first, second) = UnlikeFractions.Rewritten(a, b, c, d);
        var x = Fraction(difference ? first - second : first + second, parts);
        Dictionary<string, object> Two(bool cut) => V(
            ("firstParts", cut ? parts : b), ("firstColoured", cut ? first : a), ("secondParts", cut ? parts : d), ("secondColoured", cut ? second : c),
            ("firstCut", cut ? parts / b : 1), ("secondCut", cut ? parts / d : 1));
        var solved = V(("parts", parts), ("coloured", first), ("added", difference ? 0 : second), ("removed", difference ? second : 0));
        solved["x"] = x;
        var values = V(("a", a), ("b", b), ("c", c), ("d", d));
        var cutValues = V(("a", a), ("b", b), ("c", c), ("d", d), ("n", parts), ("e", first), ("f", second));
        var solvedValues = V(("a", a), ("b", b), ("c", c), ("d", d), ("n", parts), ("e", first), ("f", second), ("x", x));
        return
        [
            new(false, Two(cut: false), new StepText("explain.commonParts.show", values)),
            new(false, Two(cut: true), new StepText("explain.commonParts.cut", cutValues)),
            new(true, solved, new StepText(difference ? "explain.commonParts.solvedDifference" : "explain.commonParts.solvedSum", solvedValues)),
        ];
    }

    private static string Fraction(int top, int bottom) => string.Create(CultureInfo.InvariantCulture, $"{top}/{bottom}");

    /// <summary>
    /// <c>a/b · c/d</c> (specs/059 FR-003): a rectangle in <c>columns</c>, the <c>shaded</c> ones the first fraction; then cut
    /// across into <c>rows</c>, which makes <c>all</c> the equal parts; then, on the last step only, the <c>chosen</c> rows of
    /// the shaded columns, the parts <c>taken</c>, and the product <c>x</c>, with the fraction in lowest terms, <c>lowest</c>,
    /// when it can be simplified. The app draws the rectangle from these and computes nothing.
    /// </summary>
    private static List<Raw> ProductGrid(int a, int b, int c, int d)
    {
        var (taken, all) = FractionProduct.Answer(a, b, c, d);
        var (top, bottom) = FractionProduct.Lowest(a, b, c, d);
        var x = Fraction(taken, all);
        var columns = new[] { ("columns", (object)b), ("shaded", a) };
        var solved = V([.. columns, ("rows", d), ("all", all), ("chosen", c), ("taken", taken), ("x", x)]);
        var values = V(("a", a), ("b", b), ("c", c), ("d", d), ("n", all), ("e", taken), ("x", x));
        if (bottom != all)
        {
            solved["lowest"] = values["y"] = Fraction(top, bottom);
        }

        return
        [
            new(false, V(columns), new StepText("explain.fractionProduct.columns", V(("a", a), ("b", b)))),
            new(false, V([.. columns, ("rows", d), ("all", all)]), new StepText("explain.fractionProduct.rows", V(("a", a), ("b", b), ("c", c), ("d", d), ("n", all)))),
            new(true, solved, new StepText(bottom == all ? "explain.fractionProduct.solved" : "explain.fractionProduct.solvedLowest", values)),
        ];
    }

    /// <summary>
    /// <c>a/b : c/d</c> (specs/060 FR-003): two bars of one whole each, with <c>first</c> of <c>firstParts</c> and
    /// <c>second</c> of <c>secondParts</c> coloured; then both in the same equal parts, each old part cut into
    /// <c>firstCut</c> and <c>secondCut</c>; then, on the last step only, how many whole <c>times</c> the second's parts fit in
    /// the first's, the parts left, <c>rest</c>, and the quotient <c>x</c>, with the fraction in lowest terms, <c>lowest</c>,
    /// when it can be simplified. The app draws the bars from these and computes nothing.
    /// </summary>
    private static List<Raw> QuotientBars(int a, int b, int c, int d)
    {
        var (parts, first, second) = UnlikeFractions.Rewritten(a, b, c, d);
        var (top, bottom) = FractionQuotient.Answer(a, b, c, d);
        var x = bottom == 1 ? top.ToString(CultureInfo.InvariantCulture) : Fraction(top, bottom);
        var shared = UnlikeFractions.Gcd(top, bottom);
        (string, object)[] asked = [("a", a), ("b", b), ("c", c), ("d", d)];
        (string, object)[] counted = [.. asked, ("n", parts), ("e", first), ("f", second)];
        (string, object)[] cut = [("firstParts", parts), ("first", first), ("secondParts", parts), ("second", second), ("firstCut", parts / b), ("secondCut", parts / d)];
        var solved = V([.. cut, ("times", first / second), ("rest", first % second), ("x", x)]);
        var values = V([.. counted, ("x", x)]);
        if (shared > 1)
        {
            solved["lowest"] = values["y"] = Fraction(top / shared, bottom / shared);
        }

        return
        [
            new(false, V(("firstParts", b), ("first", a), ("secondParts", d), ("second", c), ("firstCut", 1), ("secondCut", 1)), new StepText("explain.fractionQuotient.show", V(asked))),
            new(false, V(cut), new StepText(b == d ? "explain.fractionQuotient.same" : "explain.fractionQuotient.cut", V(counted))),
            new(true, solved, new StepText(shared > 1 ? "explain.fractionQuotient.solvedLowest" : "explain.fractionQuotient.solved", values)),
        ];
    }

    /// <summary>
    /// <c>a + b</c> for two decimals in hundredths (specs/061 FR-004): the digits of both in columns for ones, tenths, and,
    /// when either has them, hundredths, the point under the point; then a 0 in the column where one number has no digit, or
    /// that both have as many decimals; then, on the last step only, the <c>sum</c> of every column, with what is
    /// <c>carried</c> into it, and the answer <c>x</c>, also without needless zeros, <c>shorter</c>, when that differs. An
    /// empty place is null. <c>a − b</c> (specs/062 FR-003) has the same first two steps, and then its <c>difference</c>, with
    /// the first number's digits after any exchange, <c>exchanged</c>, null where a digit stays.
    /// </summary>
    private static List<Raw> DecimalColumns(int a, int b, bool difference)
    {
        var places = Math.Max(DecimalSum.Places(a), DecimalSum.Places(b));
        int?[] Written(int n, int decimals) => DecimalSum.Digits(n).Take(places + 1).Select((digit, i) => i <= decimals ? digit : (int?)null).ToArray();
        var carried = DecimalSum.Carried(a, b).Take(places + 1).ToArray();
        var exchanged = DecimalDifference.Exchanged(a, b).Take(places + 1).ToArray();
        var exchanges = difference ? exchanged.Any(n => n is not null) : carried.Any(n => n > 0);
        var alike = DecimalSum.Places(a) == DecimalSum.Places(b);
        var answer = difference ? a - b : a + b;
        var (x, shorter) = (DecimalText.OfHundredths(answer, places), DecimalText.OfHundredths(answer));
        (string, object)[] asked = [("a", DecimalText.OfHundredths(a)), ("b", DecimalText.OfHundredths(b))];
        (string, object)[] full = [("first", Written(a, places)), ("second", Written(b, places))];
        (string, object)[] solved = difference
            ? [.. full, .. exchanges ? new (string, object)[] { ("exchanged", exchanged) } : [], ("difference", Written(answer, places)), ("x", x)]
            : [.. full, ("carried", carried), ("sum", Written(answer, places)), ("x", x)];
        var shown = V(solved);
        var values = V([.. asked, ("x", x)]);
        if (x != shorter)
        {
            shown["shorter"] = values["y"] = shorter;
        }

        var lone = Math.Min(DecimalSum.Places(a), DecimalSum.Places(b)) == DecimalSum.Places(a) ? a : b;
        var closing = $"explain.{(difference ? "decimalDifference" : "decimalColumns")}.solved{(!exchanges ? string.Empty : difference ? "Exchange" : "Carry")}{(x != shorter ? "Short" : string.Empty)}";
        return
        [
            new(false, V(("first", Written(a, DecimalSum.Places(a))), ("second", Written(b, DecimalSum.Places(b)))), new StepText("explain.decimalColumns.line", V(asked))),
            new(false, V(full), alike
                ? new StepText("explain.decimalColumns.same", V(asked))
                : new StepText("explain.decimalColumns.fill", V([.. asked, ("e", DecimalText.OfHundredths(lone)), ("f", DecimalText.OfHundredths(lone, places))]))),
            new(true, shown, new StepText(closing, values)),
        ];
    }

    /// <summary>
    /// A decimal times a whole number or a decimal as an area (specs/063 FR-003): a rectangle <c>a</c> high and <c>b</c> wide
    /// on squares with sides of 1; then cut into <c>rows</c>, one for each tenth of its height, and <c>columns</c>, one for
    /// each tenth of its width, or for each square when <c>b</c> is whole; then, on the last step only, the
    /// <c>count</c> of its parts, hundredths or tenths of a square, and the answer <c>x</c>, also without a needless zero,
    /// <c>shorter</c>, when that differs.
    /// </summary>
    private static List<Raw> DecimalArea(int a, int b)
    {
        var (rows, columns, whole) = (DecimalProduct.Rows(a), DecimalProduct.Columns(b), DecimalProduct.IsWhole(b) ? "Whole" : string.Empty);
        var answer = DecimalProduct.Answer(a, b);
        var (x, shorter) = (DecimalText.OfHundredths(answer, whole.Length > 0 ? 1 : 2), DecimalText.OfHundredths(answer));
        (string, object)[] asked = [("a", DecimalText.OfHundredths(a)), ("b", DecimalText.OfHundredths(b)), ("m", rows), ("n", columns)];
        (string, object)[] cut = [("rows", rows), ("columns", columns)];
        var shown = V([.. cut, ("count", rows * columns), ("x", x)]);
        var values = V([.. asked, ("p", rows * columns), ("x", x)]);
        if (x != shorter)
        {
            shown["shorter"] = values["y"] = shorter;
        }

        return
        [
            new(false, V(), new StepText($"explain.decimalProduct.sides{whole}", V(asked))),
            new(false, V(cut), new StepText($"explain.decimalProduct.cut{whole}", V(asked))),
            new(true, shown, new StepText($"explain.decimalProduct.solved{whole}{(x != shorter ? "Short" : string.Empty)}", values)),
        ];
    }

    /// <summary>
    /// A decimal divided by a whole number or a decimal as a bar (specs/064 FR-003): <c>a</c> as a bar of <c>tenths</c>; then
    /// cut into <c>parts</c> equal parts when <c>b</c> is whole, or into pieces of <c>size</c> tenths when it is not; then,
    /// on the last step only, the other of the two and the answer <c>x</c>.
    /// </summary>
    private static List<Raw> DecimalBar(int a, int b)
    {
        var (tenths, by, whole) = (DecimalQuotient.Tenths(a), DecimalQuotient.By(b), DecimalQuotient.IsWhole(b));
        var x = DecimalText.OfHundredths(DecimalQuotient.Answer(a, b));
        var suffix = whole ? "Whole" : string.Empty;
        (string, object)[] asked = [("a", DecimalText.OfHundredths(a)), ("b", DecimalText.OfHundredths(b)), ("m", tenths), ("n", by)];
        (string, object)[] cut = [("tenths", tenths), (whole ? "parts" : "size", by)];
        return
        [
            new(false, V(("tenths", tenths)), new StepText($"explain.decimalQuotient.start{suffix}", V(asked))),
            new(false, V(cut), new StepText($"explain.decimalQuotient.cut{suffix}", V(asked))),
            new(true, V([.. cut, (whole ? "size" : "parts", tenths / by), ("x", x)]), new StepText($"explain.decimalQuotient.solved{suffix}", V([.. asked, ("p", tenths / by), ("x", x)]))),
        ];
    }

    /// <summary>
    /// A decimal times 10 or 100 in a place value table (specs/067 FR-003): the digits of <c>a</c>, <c>first</c>, from the
    /// place <c>top</c>, 0 for ones, 1 for tens, and 2 for hundreds; then how many places each one <c>moves</c>; then, on
    /// the last step only, the digits after the move, <c>second</c>, and the answer <c>x</c>.
    /// </summary>
    private static List<Raw> PlaceShift(int a, int b)
    {
        var (top, places, moves) = (DecimalShift.Top(a, b), DecimalSum.Places(a), DecimalShift.Moves(b));
        var answer = DecimalShift.Answer(a, b);
        var x = DecimalText.OfHundredths(answer);
        (string, object)[] asked = [("a", DecimalText.OfHundredths(a)), ("b", DecimalText.OfHundredths(b))];
        (string, object)[] drawn = [("top", top), ("first", DecimalShift.Digits(a, top, places, places))];
        var solved = places < moves ? "Zero" : places == moves ? "Whole" : string.Empty;
        return
        [
            new(false, V(drawn), new StepText("explain.decimalShift.start", V(asked))),
            new(false, V([.. drawn, ("moves", moves)]), new StepText($"explain.decimalShift.move{(moves == 1 ? "One" : "Two")}", V(asked))),
            new(true, V([.. drawn, ("moves", moves), ("second", DecimalShift.Digits(answer, top, places, Math.Max(places - moves, 0))), ("x", x)]), new StepText($"explain.decimalShift.solved{solved}", V([.. asked, ("x", x)]))),
        ];
    }

    /// <summary>
    /// A number divided by 10 or 100 in the same table (specs/068 FR-003), whose columns end with the last decimal of the
    /// answer: the digits move to the right, and the ones, and also the tenths, may be left empty and get a zero.
    /// </summary>
    private static List<Raw> PlaceShiftRight(int a, int b)
    {
        var (top, moves, before) = (PlaceQuotient.Top(a), DecimalShift.Moves(b), PlaceQuotient.Decimals(a));
        var (places, answer) = (before + moves, PlaceQuotient.Answer(a, b));
        var x = DecimalText.OfHundredths(answer);
        (string, object)[] asked = [("a", DecimalText.OfHundredths(a)), ("b", DecimalText.OfHundredths(b))];
        (string, object)[] drawn = [("top", top), ("first", DecimalShift.Digits(a, top, places, before))];
        var solved = answer >= DecimalSum.One ? string.Empty : answer >= 10 ? "Ones" : "Tenths";
        return
        [
            new(false, V(drawn), new StepText("explain.placeQuotient.start", V(asked))),
            new(false, V([.. drawn, ("moves", moves)]), new StepText($"explain.placeQuotient.move{(moves == 1 ? "One" : "Two")}", V(asked))),
            new(true, V([.. drawn, ("moves", moves), ("second", DecimalShift.Digits(answer, top, places, places)), ("x", x)]), new StepText($"explain.placeQuotient.solved{solved}", V([.. asked, ("x", x)]))),
        ];
    }

    /// <summary>
    /// A fraction as a decimal, on squares that are 1 each (specs/065 FR-003): <c>squares</c> cut into <c>parts</c> each, with
    /// <c>coloured</c> of the parts coloured; then every square cut into <c>cells</c> tenths or hundredths; then, on the last step
    /// only, the <c>count</c> of those that are coloured and the decimal <c>x</c>, with <c>shorter</c> when it ends in a zero.
    /// </summary>
    private static List<Raw> DecimalSquare(int a, int b)
    {
        var (cells, wholes) = (FractionDecimal.Cells(b), a / b);
        var (each, count) = (cells / b, a * cells / b);
        var tenths = cells == 10;
        var x = DecimalText.OfHundredths(FractionDecimal.Answer(a, b), FractionDecimal.Places(b));
        var shorter = DecimalText.OfHundredths(FractionDecimal.Answer(a, b));
        var isShort = shorter != x;
        (string, object)[] drawn = [("squares", wholes + 1), ("parts", b), ("coloured", a)];
        (string, object)[] asked = [("a", a), ("b", b)];
        (string, object)[] cut = [.. asked, ("k", each)];
        (string, object)[] solved = [.. cut, ("n", count), ("x", x), .. isShort ? [("y", shorter)] : Array.Empty<(string, object)>()];
        (string, object)[] counted = [.. drawn, ("cells", cells), ("count", count), ("x", x), .. isShort ? [("shorter", shorter)] : Array.Empty<(string, object)>()];
        var solvedCode = each == 1 ? "solvedReady" : tenths ? "solvedTenths" : isShort ? "solvedHundredthsShort" : "solvedHundredths";
        return
        [
            new(false, V(drawn), new StepText($"explain.fractionDecimal.start{(wholes == 0 ? string.Empty : "More")}", V(asked))),
            new(false, V([.. drawn, ("cells", cells)]), new StepText($"explain.fractionDecimal.cut{(each == 1 ? "Ready" : tenths ? "Tenths" : "Hundredths")}", V(cut))),
            new(true, V(counted), new StepText($"explain.fractionDecimal.{solvedCode}", V(solved))),
        ];
    }

    /// <summary>
    /// A decimal as a fraction, on squares that are 1 each (specs/066 FR-003): <c>coloured</c> of the <c>parts</c> in each of the
    /// <c>squares</c> are the <c>decimal</c>; then every square is cut into its <c>cells</c>, tenths or hundredths; then, on the
    /// last step only, the fraction <c>x</c>, and the same fraction in <c>lowest</c> terms when that is another.
    /// </summary>
    private static List<Raw> PlaceSquare(int a, int b)
    {
        var shown = DecimalFraction.Decimal(a, b);
        var (top, bottom) = DecimalFraction.Lowest(a, b);
        var (x, lowest) = (FractionAnswerValidator.Written(a, b), FractionAnswerValidator.Written(top, bottom));
        var simpler = bottom != b;
        var unit = b == 10 ? "Tenths" : "Hundredths";
        (string, object)[] drawn = [("squares", (a / b) + 1), ("parts", b), ("coloured", a), ("decimal", shown)];
        (string, object)[] solved = [("n", a), ("d", shown), ("x", x), .. simpler ? [("y", lowest)] : Array.Empty<(string, object)>()];
        (string, object)[] named = [.. drawn, ("cells", b), ("x", x), .. simpler ? [("lowest", lowest)] : Array.Empty<(string, object)>()];
        return
        [
            new(false, V(drawn), new StepText($"explain.decimalFraction.start{(a < b ? string.Empty : "More")}", V(("d", shown)))),
            new(false, V([.. drawn, ("cells", b)]), new StepText($"explain.decimalFraction.cut{unit}", V(("d", shown)))),
            new(true, V(named), new StepText($"explain.decimalFraction.solved{unit}{(simpler ? "Lowest" : string.Empty)}", V(solved))),
        ];
    }

    /// <summary>
    /// A mixed number as one fraction, on bars that are 1 each (specs/070 FR-003): the <c>wholes</c> and <c>top</c> of the
    /// <c>parts</c> of one more are the number, <c>mixed</c>; then every bar is cut into its <c>cells</c>; then, on the last step
    /// only, all the coloured parts, <c>count</c>, and the fraction <c>x</c>.
    /// </summary>
    private static List<Raw> MixedBars(int a, int b, int c)
    {
        var mixed = MixedFraction.Written(a, b, c);
        var count = MixedFraction.Answer(a, b, c).Numerator;
        var x = FractionAnswerValidator.Written(count, c);
        (string, object)[] drawn = [("wholes", a), ("top", b), ("parts", c), ("mixed", mixed)];
        return
        [
            new(false, V(drawn), new StepText("explain.mixedFraction.start", V(("d", mixed)))),
            new(false, V([.. drawn, ("cells", c)]), new StepText("explain.mixedFraction.cut", V(("c", c)))),
            new(true, V([.. drawn, ("cells", c), ("count", count), ("x", x)]), new StepText("explain.mixedFraction.solved", V(("w", a), ("c", c), ("b", b), ("n", count), ("d", mixed), ("x", x)))),
        ];
    }

    /// <summary>
    /// A fraction as a mixed number, on bars that are 1 each (specs/071 FR-004): <c>coloured</c> parts, <c>parts</c> to a bar, fill
    /// <c>wholes</c> bars and <c>top</c> of the last, and are the <c>fraction</c>; then the full bars are counted, and hold
    /// <c>taken</c> of the parts; then, on the last step only, the rest are named with the answer, <c>x</c>.
    /// </summary>
    private static List<Raw> WholeBars(int a, int b)
    {
        var (w, r) = FractionMixed.Answer(a, b);
        var fraction = FractionMixed.Written(a, b);
        var taken = w * b;
        var x = MixedFraction.Written(w, r, b);
        (string, object)[] drawn = [("coloured", a), ("parts", b), ("wholes", w), ("top", r), ("fraction", fraction)];
        return
        [
            new(false, V(drawn), new StepText("explain.fractionMixed.start", V(("f", fraction), ("a", a), ("b", b)))),
            new(false, V([.. drawn, ("taken", taken)]), new StepText("explain.fractionMixed.wholes", V(("w", w), ("b", b), ("t", taken)))),
            new(true, V([.. drawn, ("taken", taken), ("x", x)]), new StepText("explain.fractionMixed.solved", V(("a", a), ("t", taken), ("r", r), ("p", $"{r}/{b}"), ("f", fraction), ("x", x)))),
        ];
    }

    /// <summary>
    /// A fraction in lowest terms, on a bar that is 1 (specs/072 FR-003): <c>coloured</c> of its <c>parts</c> are the
    /// <c>fraction</c>; then the parts are gathered in groups of <c>group</c>, the greatest common factor; then, on the last step
    /// only, a bar of the same length has each group as one part, <c>top</c> of <c>bottom</c>, and gives the answer, <c>x</c>.
    /// </summary>
    private static List<Raw> JoinedBar(int a, int b)
    {
        var fraction = Fraction(a, b);
        var g = SimplifyFraction.Factor(a, b);
        var (top, bottom) = SimplifyFraction.Answer(a, b);
        var x = Fraction(top, bottom);
        (string, object)[] drawn = [("coloured", a), ("parts", b), ("fraction", fraction)];
        return
        [
            new(false, V(drawn), new StepText("explain.simplify.start", V(("f", fraction), ("a", a), ("b", b)))),
            new(false, V([.. drawn, ("group", g)]), new StepText("explain.simplify.group", V(("a", a), ("b", b), ("g", g)))),
            new(true, V([.. drawn, ("group", g), ("top", top), ("bottom", bottom), ("x", x)]), new StepText("explain.simplify.solved", V(("a", a), ("b", b), ("g", g), ("p", top), ("q", bottom), ("f", fraction), ("x", x)))),
        ];
    }

    /// <summary>
    /// A whole number times a fraction, on bars that are 1 each (specs/073 FR-003): <c>top</c> of the <c>parts</c> of each of
    /// <c>times</c> bars; then the coloured parts are counted, <c>counts</c> after each bar and <c>count</c> in all; then, on the
    /// last step only, the product <c>x</c>, and <c>lowest</c> when it can be simplified.
    /// </summary>
    private static List<Raw> RepeatedBars(int a, int b, int c)
    {
        var fraction = Fraction(b, c);
        var product = FractionTimes.Written(a, b, c);
        var count = FractionTimes.Answer(a, b, c).Numerator;
        var x = Fraction(count, c);
        var (top, bottom) = FractionTimes.Lowest(a, b, c);
        var lowest = Fraction(top, bottom);
        (string, object)[] drawn = [("times", a), ("top", b), ("parts", c), ("product", product)];
        (string, object)[] counted = [.. drawn, ("counts", Enumerable.Range(1, a).Select(i => i * b).ToArray()), ("count", count)];
        (string, object)[] said = [("a", a), ("b", b), ("c", c), ("n", count), ("d", product), ("x", x)];
        return
        [
            new(false, V(drawn), new StepText("explain.fractionTimes.start", V(("d", product), ("a", a), ("f", fraction)))),
            new(false, V(counted), new StepText("explain.fractionTimes.count", V(("a", a), ("b", b), ("n", count)))),
            lowest == x
                ? new(true, V([.. counted, ("x", x)]), new StepText("explain.fractionTimes.solved", V(said)))
                : new(true, V([.. counted, ("x", x), ("lowest", lowest)]), new StepText("explain.fractionTimes.solvedLowest", V([.. said, ("y", lowest)]))),
        ];
    }

    /// <summary>
    /// A fraction divided by a whole number, on a rectangle that is 1 (specs/074 FR-003): <c>shaded</c> of its <c>columns</c>; then
    /// either the shaded columns in <c>shares</c> groups of <c>group</c>, or, when they cannot be shared equally, every column
    /// cut across in <c>shares</c>, which makes <c>all</c> the parts; then, on the last step only, the parts in one share,
    /// <c>taken</c>, the quotient <c>x</c>, and <c>lowest</c> when it can be simplified.
    /// </summary>
    private static List<Raw> SharedGrid(int a, int b, int c)
    {
        var (taken, bottom) = FractionShare.Answer(a, b, c);
        var x = Fraction(taken, bottom);
        var (lowestTop, lowestBottom) = FractionShare.Lowest(a, b, c);
        var lowest = Fraction(lowestTop, lowestBottom);
        (string, object)[] drawn = [("columns", b), ("shaded", a), ("shares", c)];
        (string, object)[] asked = [("a", a), ("b", b), ("c", c)];
        var start = new Raw(false, V(drawn), new StepText("explain.fractionShare.start", V(asked)));
        if (!FractionShare.Cuts(a, c))
        {
            (string, object)[] shared = [.. drawn, ("group", taken)];
            return
            [
                start,
                new(false, V(shared), new StepText("explain.fractionShare.share", V([.. asked, ("g", taken)]))),
                new(true, V([.. shared, ("taken", taken), ("x", x)]), new StepText("explain.fractionShare.solvedShared", V([.. asked, ("g", taken), ("x", x)]))),
            ];
        }

        (string, object)[] cut = [.. drawn, ("all", bottom)];
        (string, object)[] solved = [.. asked, ("n", bottom), ("x", x)];
        return
        [
            start,
            new(false, V(cut), new StepText("explain.fractionShare.cut", V([.. asked, ("n", bottom)]))),
            lowest == x
                ? new(true, V([.. cut, ("taken", taken), ("x", x)]), new StepText("explain.fractionShare.solved", V(solved)))
                : new(true, V([.. cut, ("taken", taken), ("x", x), ("lowest", lowest)]), new StepText("explain.fractionShare.solvedLowest", V([.. solved, ("y", lowest)]))),
        ];
    }

    /// <summary>
    /// A whole number divided by a fraction, on a bar of <c>wholes</c> (specs/075 FR-003); then every whole cut in
    /// <c>parts</c>, <c>size</c> of which are the fraction, with how many there are in <c>all</c> unless that is the answer; then,
    /// on the last step only, how many whole <c>times</c> the fraction fits, the parts left, <c>rest</c>, the quotient <c>x</c>, and
    /// <c>lowest</c> when it can be simplified.
    /// </summary>
    private static List<Raw> FitBar(int a, int b, int c)
    {
        var all = a * c;
        var (top, bottom) = WholeByFraction.Answer(a, b, c);
        var x = bottom == 1 ? top.ToString(CultureInfo.InvariantCulture) : Fraction(top, bottom);
        var (times, rest) = (all / b, all % b);
        (string, object)[] asked = [("a", a), ("b", b), ("c", c)];
        (string, object)[] counted = [.. asked, ("n", all)];
        (string, object)[] cut = [("wholes", a), ("parts", c), ("size", b)];
        var solved = V([.. cut, ("all", all), ("times", times), ("rest", rest), ("x", x)]);
        var (lowestTop, lowestBottom) = WholeByFraction.Lowest(a, b, c);
        StepText last;
        if (rest == 0)
        {
            last = b == 1
                ? new StepText("explain.wholeByFraction.solvedUnit", V([.. asked, ("x", x)]))
                : new StepText("explain.wholeByFraction.solvedWhole", V([.. counted, ("x", x)]));
        }
        else if (lowestBottom == bottom)
        {
            last = new StepText("explain.wholeByFraction.solved", V([.. counted, ("t", times), ("r", rest), ("x", x)]));
        }
        else
        {
            var lowest = Fraction(lowestTop, lowestBottom);
            solved["lowest"] = lowest;
            last = new StepText("explain.wholeByFraction.solvedLowest", V([.. counted, ("t", times), ("r", rest), ("x", x), ("y", lowest)]));
        }

        return
        [
            new(false, V(("wholes", a)), new StepText("explain.wholeByFraction.start", V(asked))),
            b == 1 // all the parts are then the answer
                ? new(false, V(cut), new StepText("explain.wholeByFraction.each", V(asked)))
                : new(false, V([.. cut, ("all", all)]), new StepText("explain.wholeByFraction.cut", V(counted))),
            new(true, solved, last),
        ];
    }

    /// <summary>
    /// The probability of a red ball (specs/057 FR-003): the <c>red</c> and the <c>blue</c> balls, each as likely to be
    /// drawn; then all of them counted, <c>all</c>; then, on the last step only, the probability <c>x</c>, the red over
    /// them all, with the fraction in lowest terms, <c>lowest</c>, when it can be simplified. The app draws the balls from
    /// these and computes nothing.
    /// </summary>
    private static List<Raw> ProbabilityBalls(int a, int b)
    {
        var total = Probability.Total(a, b);
        var (top, bottom) = Probability.Lowest(a, b);
        var x = Fraction(a, total);
        var balls = new[] { ("red", (object)a), ("blue", b) };
        return
        [
            new(false, V(balls), new StepText("explain.probability.start", V(("a", a), ("b", b)))),
            new(false, V([.. balls, ("all", total)]), new StepText("explain.probability.total", V(("a", a), ("b", b), ("t", total)))),
            bottom == total
                ? new(true, V([.. balls, ("all", total), ("x", x)]), new StepText("explain.probability.solved", V(("a", a), ("t", total), ("x", x))))
                : new(true, V([.. balls, ("all", total), ("x", x), ("lowest", Fraction(top, bottom))]), new StepText("explain.probability.solvedLowest", V(("a", a), ("t", total), ("x", x), ("y", Fraction(top, bottom))))),
        ];
    }

    /// <summary>
    /// A bar with <c>b</c> equal parts, <c>a</c> coloured (specs/016 FR-005): what goes under the line, what goes above
    /// it, then the fraction. <c>mark</c> says what to count in the figure. Only the last step names the fraction, and no
    /// earlier one says how many parts are coloured, because together with the number of parts that is the answer.
    /// </summary>
    private static List<Raw> FractionBar(int a, int b) =>
    [
        new(false, V(("parts", b), ("coloured", a), ("mark", "all")), new StepText("explain.fractionBar.parts", V(("b", b)))),
        new(false, V(("parts", b), ("coloured", a), ("mark", "coloured")), new StepText("explain.fractionBar.coloured", V())),
        new(true, V(("parts", b), ("coloured", a), ("mark", "none"), ("x", Fraction(a, b))), new StepText("explain.fractionBar.solved", V(("a", a), ("b", b), ("x", Fraction(a, b))))),
    ];

    /// <summary>A point on a line from 0 to 1 in <c>b</c> equal spaces, step by step as for <see cref="FractionBar"/>.</summary>
    private static List<Raw> FractionLine(int a, int b) =>
    [
        new(false, V(("parts", b), ("point", a), ("mark", "all")), new StepText("explain.fractionLine.parts", V(("b", b)))),
        new(false, V(("parts", b), ("point", a), ("mark", "toPoint")), new StepText("explain.fractionLine.point", V())),
        new(true, V(("parts", b), ("point", a), ("mark", "toPoint"), ("x", Fraction(a, b))), new StepText("explain.fractionLine.solved", V(("a", a), ("b", b), ("x", Fraction(a, b))))),
    ];

    /// <summary>
    /// <c>a/b = ?/c</c> (specs/016 FR-005): the bar for <c>a/b</c>, then each part cut into <c>c / b</c> pieces, or each
    /// <c>b / c</c> parts joined into one, then the fraction. The coloured pieces can be counted, as the groups can
    /// (specs/002); only the last step names their number.
    /// </summary>
    private static List<Raw> FractionCut(int a, int b, int c)
    {
        var cutting = c > b;
        var factor = cutting ? c / b : b / c;
        var x = a * c / b;
        Dictionary<string, object> Bar(bool changed) => V(("parts", b), ("coloured", a), ("cut", changed && cutting ? factor : 1), ("join", changed && !cutting ? factor : 1));
        var solved = Bar(changed: true);
        solved["x"] = Fraction(x, c);
        return
        [
            new(false, Bar(changed: false), new StepText("explain.fractionCut.show", V(("a", a), ("b", b)))),
            new(false, Bar(changed: true), new StepText(cutting ? "explain.fractionCut.cut" : "explain.fractionCut.join", V(("factor", factor), ("c", c)))),
            new(true, solved, new StepText(cutting ? "explain.fractionCut.solvedCut" : "explain.fractionCut.solvedJoin", V(("a", a), ("b", b), ("c", c), ("factor", factor), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>a/c + b/c</c> or <c>a/c − b/c</c> on one bar (specs/016 FR-005): the first fraction, then the parts added in the
    /// second colour or crossed out, then the result. Only the last step names it; the drawn parts can be counted.
    /// </summary>
    private static List<Raw> FractionParts(int a, int b, int c, bool difference)
    {
        var x = Fraction(difference ? a - b : a + b, c);
        Dictionary<string, object> Bar(int added, int removed) => V(("parts", c), ("coloured", a), ("added", added), ("removed", removed));
        var changed = difference ? Bar(0, b) : Bar(b, 0);
        var solved = difference ? Bar(0, b) : Bar(b, 0);
        solved["x"] = x;
        return
        [
            new(false, Bar(0, 0), new StepText("explain.fractionParts.show", V(("a", a), ("c", c)))),
            new(false, changed, new StepText(difference ? "explain.fractionParts.remove" : "explain.fractionParts.add", V(("b", b), ("c", c)))),
            new(true, solved, new StepText(difference ? "explain.fractionParts.solvedDifference" : "explain.fractionParts.solvedSum", V(("a", a), ("b", b), ("c", c), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>a/b</c> of <c>whole</c> on a bar that stands for the whole number (specs/017 FR-006): the bar, then what one part
    /// is, then the parts asked for. When one part is the answer, the middle step asks for the division and leaves its
    /// result to the last step.
    /// </summary>
    private static List<Raw> PartBar(int a, int b, int whole)
    {
        var each = whole / b;
        var x = a * each;
        Dictionary<string, object> Bar() => V(("parts", b), ("coloured", a), ("whole", whole));
        var (one, solved) = (Bar(), Bar());
        one["each"] = solved["each"] = each;
        solved["x"] = x;
        return
        [
            new(false, Bar(), new StepText("explain.partBar.show", V(("a", a), ("b", b), ("c", whole)))),
            a == 1
                ? new(false, Bar(), new StepText("explain.partBar.divide", V(("b", b), ("c", whole))))
                : new(false, one, new StepText("explain.partBar.one", V(("b", b), ("c", whole), ("each", each)))),
            new(true, solved, new StepText(a == 1 ? "explain.partBar.solvedOne" : "explain.partBar.solvedMany", V(("a", a), ("b", b), ("c", whole), ("each", each), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>a</c> of 100 squares (specs/017 FR-006): what one square is, then how to count them, with the full rows marked,
    /// then the percentage. No step before the last says how many squares or rows are coloured.
    /// </summary>
    private static List<Raw> HundredGrid(int a)
    {
        var count = a < 10 ? "squares" : a % 10 == 0 ? "rows" : "rowsAndSquares";
        return
        [
            new(false, V(("coloured", a), ("mark", "none")), new StepText("explain.hundredGrid.show", V())),
            new(false, V(("coloured", a), ("mark", a < 10 ? "none" : "rows")), new StepText($"explain.hundredGrid.{count}", V())),
            new(true, V(("coloured", a), ("mark", "none"), ("x", a)), new StepText("explain.hundredGrid.solved", V(("x", a)))),
        ];
    }

    /// <summary><c>a/b = ? %</c> on a bar that is 100 % (specs/017 FR-006), step by step as for <see cref="PartBar"/>.</summary>
    private static List<Raw> ToPercent(int a, int b)
    {
        var each = PercentParts.Whole / b;
        var x = a * each;
        Dictionary<string, object> Bar() => V(("parts", b), ("coloured", a));
        var (one, solved) = (Bar(), Bar());
        one["percent"] = solved["percent"] = each;
        solved["x"] = x;
        return
        [
            new(false, Bar(), new StepText("explain.toPercent.show", V(("a", a), ("b", b)))),
            a == 1
                ? new(false, Bar(), new StepText("explain.toPercent.divide", V(("b", b))))
                : new(false, one, new StepText("explain.toPercent.one", V(("b", b), ("each", each)))),
            new(true, solved, new StepText(a == 1 ? "explain.toPercent.solvedOne" : "explain.toPercent.solvedMany", V(("a", a), ("b", b), ("each", each), ("x", x)))),
        ];
    }

    private static bool PercentOfSupports(int percent, int whole) =>
        percent is >= 1 and < PercentParts.Whole && PercentParts.Of(percent).Parts is var parts && PercentParts.Supports(parts) && PartSize.Supports(whole, parts);

    /// <summary>
    /// <c>percent %</c> of <c>whole</c> on one bar with both scales (specs/017 FR-006): the whole is 100 %, then the bar is
    /// cut into the fewest parts that show the percentage, then as for <see cref="PartBar"/>.
    /// </summary>
    private static List<Raw> PercentOf(int percent, int whole)
    {
        var (coloured, parts) = PercentParts.Of(percent);
        var (eachPercent, each) = (PercentParts.Whole / parts, whole / parts);
        var x = coloured * each;
        Dictionary<string, object> Bar() => V(("parts", parts), ("coloured", coloured), ("whole", whole), ("percent", eachPercent));
        var (one, solved) = (Bar(), Bar());
        one["each"] = solved["each"] = each;
        solved["x"] = x;
        return
        [
            new(false, V(("parts", 1), ("coloured", 0), ("whole", whole)), new StepText("explain.percentOf.show", V(("b", whole)))),
            new(false, Bar(), new StepText("explain.percentOf.parts", V(("a", percent), ("parts", parts), ("part", eachPercent)))),
            coloured == 1
                ? new(false, Bar(), new StepText("explain.percentOf.divide", V(("b", whole), ("parts", parts))))
                : new(false, one, new StepText("explain.percentOf.one", V(("b", whole), ("parts", parts), ("each", each)))),
            new(true, solved, new StepText(coloured == 1 ? "explain.percentOf.solvedOne" : "explain.percentOf.solvedMany", V(("a", percent), ("b", whole), ("parts", parts), ("coloured", coloured), ("each", each), ("x", x)))),
        ];
    }

    /// <summary>
    /// The perimeter of a rectangle on a grid (specs/018 FR-006): the way around, then the two sides that meet at the
    /// bottom left, counted, then all four added. No step before the last adds more than two sides.
    /// </summary>
    private static List<Raw> GridPerimeter(int a, int b)
    {
        var x = RectangleFigure.Perimeter(a, b);
        Dictionary<string, object> Grid(string mark) => V(("width", a), ("height", b), ("mark", mark));
        var solved = Grid("all");
        solved["x"] = x;
        return
        [
            new(false, Grid("none"), new StepText("explain.gridRectangle.around", V())),
            new(false, Grid("sides"), new StepText("explain.gridRectangle.sides", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.gridRectangle.solvedPerimeter", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>The area of a rectangle on a grid (specs/018 FR-006): what area is, then the rows, then rows times squares in each.</summary>
    private static List<Raw> GridArea(int a, int b)
    {
        var x = RectangleFigure.Area(a, b);
        Dictionary<string, object> Grid(string mark) => V(("width", a), ("height", b), ("mark", mark));
        var solved = Grid("rows");
        solved["x"] = x;
        return
        [
            new(false, Grid("none"), new StepText("explain.gridRectangle.cover", V())),
            new(false, Grid("rows"), new StepText("explain.gridRectangle.rows", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.gridRectangle.solvedArea", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>The perimeter of a rectangle with its sides in cm (specs/018 FR-006): two sides given, then all four, then their sum.</summary>
    private static List<Raw> SidePerimeter(int a, int b)
    {
        var x = RectangleFigure.Perimeter(a, b);
        Dictionary<string, object> Sketch(string labels) => V(("width", a), ("height", b), ("labels", labels), ("squares", false));
        var solved = Sketch("four");
        solved["x"] = x;
        return
        [
            new(false, Sketch("two"), new StepText("explain.sideRectangle.show", V(("a", a), ("b", b)))),
            new(false, Sketch("four"), new StepText("explain.sideRectangle.opposite", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.sideRectangle.solvedPerimeter", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>The area of a rectangle with its sides in cm (specs/018 FR-006): the sides, then squares of 1 cm² in rows, then rows times squares.</summary>
    private static List<Raw> SideArea(int a, int b)
    {
        var x = RectangleFigure.Area(a, b);
        Dictionary<string, object> Sketch(bool squares) => V(("width", a), ("height", b), ("labels", "two"), ("squares", squares));
        var solved = Sketch(true);
        solved["x"] = x;
        return
        [
            new(false, Sketch(false), new StepText("explain.sideRectangle.show", V(("a", a), ("b", b)))),
            new(false, Sketch(true), new StepText("explain.sideRectangle.squares", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.sideRectangle.solvedArea", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// The area of an L-shape (specs/018 FR-006): the figure, then a cut into two rectangles, then the area of each, then
    /// their sum. Each part is smaller than the whole, so no step before the last names the answer.
    /// </summary>
    private static List<Raw> LArea(int a, int b, int c, int d)
    {
        var (bottom, top) = LShapeFigure.Cut(a, b, c, d);
        var (bottomArea, topArea) = ((long)bottom.Width * bottom.Height, (long)top.Width * top.Height);
        var x = LShapeFigure.Area(a, b, c, d);
        Dictionary<string, object> Shape(string mark) => V(("width", a), ("height", b), ("cutWidth", c), ("cutHeight", d), ("mark", mark));
        var (parts, solved) = (Shape("parts"), Shape("parts"));
        parts["bottom"] = solved["bottom"] = bottomArea;
        parts["top"] = solved["top"] = topArea;
        solved["x"] = x;
        return
        [
            new(false, Shape("none"), new StepText("explain.lShape.showArea", V())),
            new(false, Shape("split"), new StepText("explain.lShape.split", V())),
            new(false, parts, new StepText("explain.lShape.parts", V(("bottomWidth", bottom.Width), ("bottomHeight", bottom.Height), ("bottom", bottomArea), ("topWidth", top.Width), ("topHeight", top.Height), ("top", topArea)))),
            new(true, solved, new StepText("explain.lShape.solvedArea", V(("bottom", bottomArea), ("top", topArea), ("x", x)))),
        ];
    }

    /// <summary>
    /// The perimeter of an L-shape (specs/018 FR-006): the way around, then each of its six sides counted, then their sum,
    /// from the bottom left corner to the right. The figure gets the six lengths from here, so the app computes none.
    /// </summary>
    private static List<Raw> LPerimeter(int a, int b, int c, int d)
    {
        var sides = LShapeFigure.Sides(a, b, c, d);
        var x = RectangleFigure.Perimeter(a, b);
        Dictionary<string, object> Shape(string mark) => V(("width", a), ("height", b), ("cutWidth", c), ("cutHeight", d), ("mark", mark));
        var (marked, solved) = (Shape("sides"), Shape("sides"));
        marked["sides"] = solved["sides"] = sides;
        solved["x"] = x;
        var named = V(sides.Select((s, i) => ($"s{i + 1}", (object)s)).ToArray());
        var sum = V(sides.Select((s, i) => ($"s{i + 1}", (object)s)).Append(("x", x)).ToArray());
        return
        [
            new(false, Shape("none"), new StepText("explain.lShape.showPerimeter", V())),
            new(false, marked, new StepText("explain.lShape.sides", named)),
            new(true, solved, new StepText("explain.lShape.solvedPerimeter", sum)),
        ];
    }

    /// <summary>
    /// A square number <c>a²</c> (specs/019 FR-006): the square <c>a</c> by <c>a</c> on a grid, its rows, then <c>a · a</c>.
    /// The figure is the grid-rectangle's, so a square number reads as the area it is.
    /// </summary>
    private static List<Raw> GridSquare(int a)
    {
        var x = PowerFigure.Value(a, 2);
        Dictionary<string, object> Grid(string mark) => V(("width", a), ("height", a), ("mark", mark));
        var solved = Grid("rows");
        solved["x"] = x;
        return
        [
            new(false, Grid("none"), new StepText("explain.gridSquare.show", V(("a", a)))),
            new(false, Grid("rows"), new StepText("explain.gridSquare.rows", V(("a", a)))),
            new(true, solved, new StepText("explain.gridSquare.solvedSquare", V(("a", a), ("x", x)))),
        ];
    }

    /// <summary>
    /// A square root <c>√a</c> (specs/019 FR-006): the square of <c>a</c> squares, its rows to count, then the root times
    /// itself. The grid shows its side, as any grid shows its rows; no step before the last writes it.
    /// </summary>
    private static List<Raw> GridRoot(int a, int root)
    {
        Dictionary<string, object> Grid(string mark) => V(("width", root), ("height", root), ("mark", mark));
        var solved = Grid("rows");
        solved["x"] = root;
        return
        [
            new(false, Grid("none"), new StepText("explain.gridSquare.root", V(("a", a)))),
            new(false, Grid("rows"), new StepText("explain.gridSquare.count", V(("a", a)))),
            new(true, solved, new StepText("explain.gridSquare.solvedRoot", V(("a", a), ("x", root)))),
        ];
    }

    /// <summary>
    /// A power <c>a^b</c> (specs/019 FR-006): its <c>b</c> factors, then one more multiplied in each step, from the left.
    /// The visual's <c>factors</c> are what is left to multiply: the product so far, then the factors not yet used.
    /// </summary>
    private static List<Raw> Factors(int a, int b)
    {
        var products = PowerFigure.Products(a, b);
        var x = products[^1];
        Dictionary<string, object> Row(int used) =>
            V(("base", a), ("exponent", b), ("factors", new[] { products[used - 1] }.Concat(Enumerable.Repeat((long)a, b - used)).ToArray()));
        var steps = new List<Raw> { new(false, Row(1), new StepText("explain.factors.show", V(("a", a), ("b", b)))) };
        for (var used = 2; used < b; used++)
        {
            steps.Add(new(false, Row(used), new StepText("explain.factors.multiply", V(("p", products[used - 2]), ("a", a), ("q", products[used - 1])))));
        }

        var solved = Row(b);
        solved["x"] = x;
        steps.Add(new(true, solved, new StepText("explain.factors.solved", V(("p", products[^2]), ("a", a), ("b", b), ("x", x)))));
        return steps;
    }

    /// <summary>
    /// The hypotenuse of short sides <c>a</c> and <c>b</c> (specs/019 FR-006): the triangle, a square on each short side,
    /// their sum as the square on the longest side, then its root. The triangle is drawn to scale from <c>a</c> and <c>b</c>.
    /// </summary>
    private static List<Raw> TriangleHypotenuse(int a, int b, int c)
    {
        var (aa, bb) = ((long)a * a, (long)b * b);
        var cc = aa + bb;
        Dictionary<string, object> Triangle(string mark) => V(("across", a), ("up", b), ("find", "long"), ("mark", mark));
        var squares = Triangle("squares");
        squares["acrossSquare"] = aa;
        squares["upSquare"] = bb;
        var (sum, solved) = (Triangle("all"), Triangle("all"));
        sum["acrossSquare"] = solved["acrossSquare"] = aa;
        sum["upSquare"] = solved["upSquare"] = bb;
        sum["longSquare"] = solved["longSquare"] = cc;
        solved["x"] = c;
        return
        [
            new(false, Triangle("none"), new StepText("explain.triangle.showHypotenuse", V(("a", a), ("b", b)))),
            new(false, squares, new StepText("explain.triangle.squares", V(("a", a), ("aa", aa), ("b", b), ("bb", bb)))),
            new(false, sum, new StepText("explain.triangle.sum", V(("aa", aa), ("bb", bb), ("s", cc)))),
            new(true, solved, new StepText("explain.triangle.solvedHypotenuse", V(("s", cc), ("x", c)))),
        ];
    }

    /// <summary>
    /// A short side from the other, <c>a</c>, and the hypotenuse <c>b</c> (specs/019 FR-006): the triangle, a square on each
    /// known side, their difference as the missing square, then its root. The triangle is drawn to scale, so the squares'
    /// sizes agree with their areas: like the square-root grid, the visual carries the missing side as <c>up</c>, a size to
    /// draw, and names it only as <c>x</c> on the last step. The figure marks that side "?" until then.
    /// </summary>
    private static List<Raw> TriangleLeg(int a, int b, int leg)
    {
        var (aa, bb) = ((long)a * a, (long)b * b);
        var missing = bb - aa;
        Dictionary<string, object> Triangle(string mark) => V(("across", a), ("up", leg), ("long", b), ("find", "up"), ("mark", mark));
        var squares = Triangle("squares");
        squares["acrossSquare"] = aa;
        squares["longSquare"] = bb;
        var (difference, solved) = (Triangle("all"), Triangle("all"));
        difference["acrossSquare"] = solved["acrossSquare"] = aa;
        difference["longSquare"] = solved["longSquare"] = bb;
        difference["upSquare"] = solved["upSquare"] = missing;
        solved["x"] = leg;
        return
        [
            new(false, Triangle("none"), new StepText("explain.triangle.showLeg", V(("a", a), ("b", b)))),
            new(false, squares, new StepText("explain.triangle.squares", V(("a", a), ("aa", aa), ("b", b), ("bb", bb)))),
            new(false, difference, new StepText("explain.triangle.difference", V(("aa", aa), ("bb", bb), ("s", missing)))),
            new(true, solved, new StepText("explain.triangle.solvedLeg", V(("s", missing), ("x", leg)))),
        ];
    }

    /// <summary>
    /// <c>a</c> equal groups of <c>b</c> (specs/020 FR-006): the groups, then each counted, then the running totals and
    /// <c>a · b</c>. The totals come on the last step only, since the last of them is the answer.
    /// </summary>
    private static List<Raw> EqualGroups(int a, int b)
    {
        var x = a * b;
        Dictionary<string, object> Groups(string mark) => V(("groups", a), ("size", b), ("mark", mark));
        var solved = Groups("groups");
        solved["totals"] = Multiplication.Totals(a, b);
        solved["x"] = x;
        return
        [
            new(false, Groups("none"), new StepText("explain.equalGroups.show", V(("a", a), ("b", b)))),
            new(false, Groups("groups"), new StepText("explain.equalGroups.count", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.equalGroups.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>a · b</c> (specs/020 FR-006): <c>a</c> rows of <c>b</c> squares on a grid, the rows marked, then the running
    /// totals beside them and the product. The grid is the grid-rectangle's, so a product reads as the area it is.
    /// </summary>
    private static List<Raw> TimesArray(int a, int b)
    {
        var x = a * b;
        Dictionary<string, object> Grid(string mark) => V(("width", b), ("height", a), ("mark", mark));
        var solved = Grid("rows");
        solved["totals"] = Multiplication.Totals(a, b);
        solved["x"] = x;
        return
        [
            new(false, Grid("none"), new StepText("explain.times.show", V(("a", a), ("b", b)))),
            new(false, Grid("rows"), new StepText("explain.times.rows", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.times.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    /// <summary>
    /// <c>a : b</c> (specs/020 FR-006): <c>a</c> squares laid in rows of <c>b</c>, the rows to count, then the running
    /// totals and the product turned round. The grid shows its rows, as any grid does; no step before the last writes them.
    /// </summary>
    private static List<Raw> DivisionArray(int a, int b)
    {
        var x = a / b;
        Dictionary<string, object> Grid(string mark) => V(("width", b), ("height", x), ("mark", mark));
        var solved = Grid("rows");
        solved["totals"] = Multiplication.Totals(x, b);
        solved["x"] = x;
        return
        [
            new(false, Grid("none"), new StepText("explain.quotient.show", V(("a", a), ("b", b)))),
            new(false, Grid("rows"), new StepText("explain.quotient.count", V(("a", a), ("b", b)))),
            new(true, solved, new StepText("explain.quotient.solved", V(("a", a), ("b", b), ("x", x)))),
        ];
    }

    private static List<Raw> MakeTen(int a, int b)
    {
        var need = 10 - a;
        var rest = b - need;
        string[] Frame(int filled, int marked) => Enumerable.Range(0, 10).Select(i => i < filled ? "a" : i < filled + marked ? "b" : "empty").ToArray();
        return
        [
            new(false, V(("frame", Frame(a, 0)), ("loose", b)), new StepText("explain.makeTen.frame", V(("a", a), ("b", b)))),
            new(false, V(("frame", Frame(a, 0)), ("loose", b), ("need", need)), new StepText("explain.makeTen.need", V(("a", a), ("need", need)))),
            new(false, V(("frame", Frame(a, need)), ("loose", rest), ("split", V(("need", need), ("rest", rest)))), new StepText("explain.makeTen.split", V(("a", a), ("b", b), ("need", need), ("rest", rest)))),
            new(true, V(("frame", Frame(a, need)), ("loose", rest), ("split", V(("need", need), ("rest", rest))), ("total", a + b)), new StepText("explain.makeTen.total", V(("ten", 10), ("rest", rest), ("sum", a + b)))),
        ];
    }
}
