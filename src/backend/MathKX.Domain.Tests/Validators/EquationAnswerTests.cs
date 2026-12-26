using MathKX.Content;
using MathKX.Domain.Content;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Tests.Content;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Validators;

/// <summary><c>equation-answer@1</c> (specs/009 FR-002): x in x + a = b, with one code in the stated precedence.</summary>
public sealed class EquationAnswerTests
{
    private static readonly EquationAnswerValidator Validator = new();

    private static Instance Equation(int a, int b) => new(
        new InstanceIdentity("algebra.one-step.within-10", 1, null),
        "algebra.one-step-equations",
        a,
        b,
        new RepresentationRoles(["balance"], ["balance"]),
        new NamedVersion("unknown-addend", 1),
        new NamedVersion("equation-answer", 1),
        QuestionForms.UnknownAddend);

    private static ValidationResult Judge(int a, int b, string text) => Validator.Validate(Equation(a, b), ResponseArtifact.ReadInteger(text));

    [Theory]
    [InlineData(2, 9, "7", FeedbackCodes.EquationCorrect)]
    [InlineData(2, 9, "11", FeedbackCodes.EquationAdded)]
    [InlineData(2, 9, "9", FeedbackCodes.EquationTotal)]
    [InlineData(2, 9, "2", FeedbackCodes.EquationAddend)]
    [InlineData(2, 9, "6", FeedbackCodes.EquationOffByOne)]
    [InlineData(2, 9, "8", FeedbackCodes.EquationOffByOne)]
    [InlineData(2, 9, "4", FeedbackCodes.EquationGeneric)]
    [InlineData(4, 8, "4", FeedbackCodes.EquationCorrect)] // a = x: the correct answer wins over "the addend"
    [InlineData(1, 5, "5", FeedbackCodes.EquationTotal)] // b is also one away from x = 4: "the total" comes first
    [InlineData(2, 9, "2147483647", FeedbackCodes.EquationGeneric)] // no overflow
    [InlineData(2, 9, "-2147483648", FeedbackCodes.EquationGeneric)]
    public void Chooses_one_code_in_precedence_order(int a, int b, string text, string code)
    {
        Assert.Equal(code, Judge(a, b, text).Code);
    }

    [Fact]
    public void Only_a_correct_result_carries_x()
    {
        var correct = Judge(3, 7, "4");
        Assert.Equal(ValidationStatus.Correct, correct.Status);
        Assert.Equal(4, correct.Values["x"]);
        Assert.Equal(new NamedVersion("equation-answer", 1), correct.Validator);

        var wrong = Judge(3, 7, "10");
        Assert.Equal(ValidationStatus.Incorrect, wrong.Status);
        Assert.False(wrong.Values.ContainsKey("x"));
        Assert.Equal(10, wrong.Values["v"]);
    }

    [Theory]
    [InlineData("", FeedbackCodes.InvalidEmpty)]
    [InlineData("x", FeedbackCodes.InvalidNotAnInteger)]
    public void Input_guidance_is_the_same_as_for_addition(string text, string code)
    {
        var result = Judge(3, 7, text);
        Assert.Equal(ValidationStatus.InvalidResponse, result.Status);
        Assert.Equal(code, result.Code);
    }

    [Fact]
    public void Expects_b_minus_a_and_asks_the_unknown_addend()
    {
        Assert.Equal(4, Validator.ExpectedAnswer(Equation(3, 7)));
        Assert.Equal(QuestionForms.UnknownAddend, Validator.Form);
        Assert.Equal("x + 3 = 7", Equation(3, 7).Prompt);
    }

    [Fact]
    public void Every_generated_definition_pairs_a_validator_with_a_generator_of_its_form()
    {
        // PR 63 review: the content check refuses a mismatch; this holds the shipped content to the same rule.
        var catalog = ContentLoader.Load(RepositoryContent.Root);
        var relations = new Dictionary<string, string> { [QuestionForms.Addition] = "sum-of-two-operands", [QuestionForms.UnknownAddend] = "unknown-addend", [QuestionForms.UnknownFactor] = "unknown-factor", [QuestionForms.TwoStep] = "two-step", [QuestionForms.BothSides] = "both-sides", [QuestionForms.MissingPart] = "missing-part-to-ten", [QuestionForms.IntegerSum] = "integer-sum", [QuestionForms.IntegerDifference] = "integer-difference", [QuestionForms.FractionPart] = "fraction-part", [QuestionForms.FractionPoint] = "fraction-part", [QuestionForms.EqualFraction] = "equal-fraction", [QuestionForms.FractionSum] = "fraction-sum", [QuestionForms.FractionDifference] = "fraction-difference", [QuestionForms.FractionOf] = "fraction-of", [QuestionForms.HundredGrid] = "hundred-grid", [QuestionForms.FractionPercent] = "fraction-percent", [QuestionForms.PercentOf] = "percent-of", [QuestionForms.GridPerimeter] = "rectangle", [QuestionForms.SidePerimeter] = "rectangle", [QuestionForms.GridArea] = "rectangle", [QuestionForms.SideArea] = "rectangle", [QuestionForms.LArea] = "l-shape", [QuestionForms.LPerimeter] = "l-shape", [QuestionForms.SquareNumber] = "power", [QuestionForms.Power] = "power", [QuestionForms.SquareRoot] = "square-root", [QuestionForms.Hypotenuse] = "right-triangle", [QuestionForms.Leg] = "right-triangle-leg", [QuestionForms.GroupsOf] = "product", [QuestionForms.Times] = "product", [QuestionForms.Quotient] = "quotient", [QuestionForms.SignedProduct] = "signed-product", [QuestionForms.SignedQuotient] = "signed-quotient", [QuestionForms.UnlikeFractionSum] = "unlike-fraction-sum", [QuestionForms.UnlikeFractionDifference] = "unlike-fraction-difference", [QuestionForms.SignedEquation] = "signed-equation", [QuestionForms.PlusTimes] = "plus-times", [QuestionForms.MinusTimes] = "minus-times", [QuestionForms.BracketsTimes] = "brackets-times", [QuestionForms.CommonFactor] = "common-factor", [QuestionForms.CommonMultiple] = "common-multiple", [QuestionForms.Round] = "round", [QuestionForms.PlaceValue] = "place-value", [QuestionForms.LengthUnit] = "length-unit", [QuestionForms.TimeUnit] = "time-unit", [QuestionForms.VolumeUnit] = "volume-unit", [QuestionForms.MassUnit] = "mass-unit", [QuestionForms.MissingAngle] = "missing-angle", [QuestionForms.Mean] = "mean", [QuestionForms.CuboidVolume] = "cuboid", [QuestionForms.CuboidSurface] = "cuboid-surface", [QuestionForms.TriangleArea] = "triangle-area", [QuestionForms.ParallelogramArea] = "parallelogram-area", [QuestionForms.TrapezoidArea] = "trapezoid-area", [QuestionForms.Substitution] = "substitution", [QuestionForms.UnitRate] = "unit-rate", [QuestionForms.RatioShare] = "ratio-share", [QuestionForms.Discount] = "discount", [QuestionForms.Markup] = "markup", [QuestionForms.Distance] = "distance", [QuestionForms.Slope] = "slope", [QuestionForms.Intercept] = "intercept", [QuestionForms.DataRange] = "range", [QuestionForms.NumberSequence] = "sequence", [QuestionForms.Median] = "median", [QuestionForms.FindPercent] = "find-percent", [QuestionForms.Probability] = "probability", [QuestionForms.FractionProduct] = "fraction-product", [QuestionForms.FractionQuotient] = "fraction-quotient", [QuestionForms.DecimalSum] = "decimal-sum", [QuestionForms.DecimalDifference] = "decimal-difference", [QuestionForms.DecimalProduct] = "decimal-product", [QuestionForms.DecimalQuotient] = "decimal-quotient", [QuestionForms.FractionDecimal] = "fraction-decimal", [QuestionForms.DecimalFraction] = "decimal-fraction", [QuestionForms.MixedFraction] = "mixed-fraction", [QuestionForms.FractionMixed] = "fraction-mixed", [QuestionForms.SimplifyFraction] = "simplify-fraction", [QuestionForms.FractionTimes] = "fraction-times", [QuestionForms.FractionShare] = "fraction-share", [QuestionForms.WholeByFraction] = "whole-by-fraction", [QuestionForms.CircleCircumference] = "circle-circumference", [QuestionForms.PyramidVolume] = "pyramid-volume", [QuestionForms.AreaUnit] = "area-unit", [QuestionForms.LineZero] = "line-zero", [QuestionForms.SpeedUnit] = "speed-unit", [QuestionForms.PolygonAngles] = "polygon-angles", [QuestionForms.ExpectedCount] = "expected-count", [QuestionForms.LongProduct] = "long-product", [QuestionForms.SimilarTriangles] = "similar-triangles", [QuestionForms.TwoDigitQuotient] = "two-digit-quotient", [QuestionForms.DivisionRemainder] = "division-remainder", [QuestionForms.TwoDigitProduct] = "two-digit-product", [QuestionForms.TwoDigitDifference] = "two-digit-difference", [QuestionForms.TwoDigitSum] = "two-digit-sum", [QuestionForms.TakeAway] = "take-away", [QuestionForms.EquationPair] = "equation-pair", [QuestionForms.RepeatedGrowth] = "repeated-growth", [QuestionForms.GrowthFactor] = "growth-factor", [QuestionForms.FactorOut] = "factor-out", [QuestionForms.ExpandBrackets] = "expand-brackets", [QuestionForms.LikeTerms] = "like-terms", [QuestionForms.StandardForm] = "standard-form", [QuestionForms.PowerRule] = "power-rule", [QuestionForms.Combinations] = "combinations", [QuestionForms.SimpleInterest] = "simple-interest", [QuestionForms.MapScale] = "map-scale", [QuestionForms.TravelSpeed] = "travel-speed", [QuestionForms.TravelTime] = "travel-time", [QuestionForms.CylinderVolume] = "cylinder-volume", [QuestionForms.CircleDiameter] = "circle-diameter", [QuestionForms.CircleArea] = "circle-area", [QuestionForms.DecimalShift] = "decimal-shift", [QuestionForms.PlaceQuotient] = "place-quotient", [QuestionForms.DecimalRound] = "decimal-round", [QuestionForms.PercentWhole] = "percent-whole", [QuestionForms.CutPercent] = "cut-percent", [QuestionForms.RisePercent] = "rise-percent", [QuestionForms.PerimeterSide] = "perimeter-side", [QuestionForms.AreaSide] = "area-side", [QuestionForms.BoxHeight] = "box-height", [QuestionForms.MeanMissing] = "mean-missing" };
        foreach (var definition in catalog.Definitions.Values.Where(d => d.Generator is not null))
        {
            var form = catalog.Validators[definition.Validator.Key].Form;
            Assert.Equal(relations[form], catalog.Generators[definition.Generator!.Key].Relation);
        }
    }

    [Fact]
    public void The_registry_implements_every_registered_validator_and_agrees_with_its_entry()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);
        var registry = ValidatorRegistry.Default();
        Assert.Equal(catalog.Validators.Keys.Order(StringComparer.Ordinal), registry.Keys.Order(StringComparer.Ordinal));

        foreach (var (key, registered) in catalog.Validators)
        {
            Assert.Equal(registered.Form, registry.Get(new NamedVersion(registered.Name, registered.Version)).Form);
        }

        var entry = catalog.Validators["equation-answer@1"];
        Assert.Equal("integer", entry.Artifact.Type);
        Assert.Equal(FeedbackCodes.EquationMisconceptions.Order(StringComparer.Ordinal), entry.Emits.Order(StringComparer.Ordinal));
        Assert.All(entry.Emits, code => Assert.Equal("equation-answer", catalog.MisconceptionCodes[code].Validator));
        Assert.Throws<UnknownValidatorException>(() => registry.Get(new NamedVersion("equation-answer", 2)));
    }
}
