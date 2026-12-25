using MathKX.Domain.Explanations;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Lessons;
using MathKX.Domain.Tests.Explanations;
using MathKX.Domain.Validators;

namespace MathKX.Domain.Tests.Lessons;

/// <summary>What the reviews of the topics from specs/095 to specs/104 found that a lesson could show without it being counted, or the other way round.</summary>
public class TopicReviewDisclosureTests
{
    private static readonly TopicHarness Topic = new("numbers.multiplying-two-digit-numbers", "multiplying-two-digit-numbers", QuestionForms.TwoDigitProduct, "split-rectangle", SignedGenerator.TwoDigitProduct());

    private static Instance Asked(string form, int[] n) => Topic.Asked(form, n[0], n[1], n.Length > 2 ? n[2] : null, n.Length > 3 ? n[3] : null);

    private static DisclosureDecision Written(Instance question, params string[] expressions) =>
        LessonDisclosure.For(new LessonFacts([.. expressions.Select(e => new LessonExpression(e))], []), question);

    [Theory]
    // Brackets and groups that change nothing.
    [InlineData(QuestionForms.TwoDigitProduct, new[] { 23, 4 }, "{23} \\cdot 4 = 92", true)]
    [InlineData(QuestionForms.TwoDigitProduct, new[] { 23, 4 }, "(23) \\cdot (4) = 92", true)]
    [InlineData(QuestionForms.TwoDigitProduct, new[] { 23, 4 }, "{23} \\cdot 4 = 82", false)]
    [InlineData(QuestionForms.DivisionRemainder, new[] { 17, 5 }, "17 - (3 \\cdot 5) = 2", true)]
    [InlineData(QuestionForms.DivisionRemainder, new[] { 17, 5 }, "17 = (3 \\cdot 5) + 2", true)]
    [InlineData(QuestionForms.DivisionRemainder, new[] { 17, 5 }, "17 - (3 \\cdot 5)", false)]
    [InlineData(QuestionForms.DivisionRemainder, new[] { 17, 5 }, "17 - (3 \\cdot 4) = 5", false)]
    // Two two-digit numbers, one of them as any sum.
    [InlineData(QuestionForms.LongProduct, new[] { 23, 14 }, "(10 + 10 + 3) \\cdot 14 = 322", true)]
    [InlineData(QuestionForms.LongProduct, new[] { 23, 14 }, "(10 + 10 + 3)(10 + 4) = 322", true)]
    [InlineData(QuestionForms.LongProduct, new[] { 23, 14 }, "(10 + 10 + 4) \\cdot 14 = 336", false)]
    // One and a half times, however the number is written.
    [InlineData(QuestionForms.SimilarTriangles, new[] { 8, 10, 12 }, "10 \\cdot 1.50 = 15", true)]
    [InlineData(QuestionForms.SimilarTriangles, new[] { 8, 10, 12 }, "1{,}5 \\cdot 10 = 15", true)]
    [InlineData(QuestionForms.SimilarTriangles, new[] { 8, 10, 12 }, "10 \\cdot 1,05 = 10,5", false)]
    // The red share of the draws, and not just the same numbers.
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "5 \\cdot 300 : 50 = 30", false)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "50 \\cdot 3 : (3 + 2) = 30", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "\\frac{50 \\cdot 3}{3 + 2} = 30", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "50 : 5 \\cdot 3 = 30", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "50 : (5 : 3) = 30", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "0,6 \\cdot 50 = 30", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "50 \\cdot 3 : (3 + 2)", false)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "50 - 20 = 30", false)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "0.6 \\cdot 50 = 30.0", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "0,6 \\cdot 50 = 30,0", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "0,6 \\cdot 50 = 30,5", false)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 2, 4, 30 }, "2/6 = 10/30", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "3.0/5 = 30/50", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "\\frac{3.0}{5} = \\frac{30}{50}", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "\\frac{3{,}0}{5} = \\frac{30}{50}", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "3/5 = 30.0/50", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "30.0/50 = 30/50", false)] // the same fraction twice
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "6000000/10000000 = 30/50", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, "0/0 = 30/50", false)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 8, 12, 100 }, "4/10 = 40/100", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 8, 12, 100 }, "\\frac{40}{100} = \\frac{2}{5}", true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 8, 12, 100 }, "40/100 = 40/100", false)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 8, 12, 100 }, "3/10 = 30/100", false)]
    // The last angle, with both totals worked out in it.
    [InlineData(QuestionForms.PolygonAngles, new[] { 4, 290 }, "(4 - 2) \\cdot 180 - (100 + 80 + 110) = 70", true)]
    [InlineData(QuestionForms.PolygonAngles, new[] { 4, 290 }, "2 \\cdot 180 - 100 - 80 - 110 = 70", true)]
    [InlineData(QuestionForms.PolygonAngles, new[] { 4, 290 }, "((4 - 2) \\cdot 180) - (100 + 80 + 110) = 70", true)]
    [InlineData(QuestionForms.PolygonAngles, new[] { 4, 290 }, "100 + 80 + 110 + 70 = 2 \\cdot 180", true)]
    [InlineData(QuestionForms.PolygonAngles, new[] { 4, 290 }, "(4 - 2) \\cdot 180 - (100 + 80 + 110)", false)]
    [InlineData(QuestionForms.PolygonAngles, new[] { 4, 290 }, "3 \\cdot 180 - (100 + 80 + 110) = 250", false)]
    // Speeds, with the seconds of an hour worked out, and thousands apart.
    [InlineData(QuestionForms.SpeedUnit, new[] { 90, 2 }, "90 000 : (60 \\cdot 60) = 25", true)]
    [InlineData(QuestionForms.SpeedUnit, new[] { 90, 2 }, "90\\,000 : 3600 = 25", true)]
    [InlineData(QuestionForms.SpeedUnit, new[] { 90, 2 }, "90 000/3600 = 25", true)]
    [InlineData(QuestionForms.SpeedUnit, new[] { 90, 2 }, "90 000 : 60 = 1500", false)]
    // Three digits after one space are thousands, as the app reads them, and not the top of a mixed number.
    [InlineData(QuestionForms.FractionMixed, new[] { 5, 2 }, "5/2 = 2 100/200", false)]
    [InlineData(QuestionForms.FractionMixed, new[] { 5, 2 }, "5/2 = 2\\frac{100}{200}", true)]
    [InlineData(QuestionForms.FractionMixed, new[] { 5, 2 }, "2 500/1000 = 2 1/2", true)]
    [InlineData(QuestionForms.FractionMixed, new[] { 5, 2 }, "5/2 = 2 1/2", true)]
    // A line set to zero in one go.
    [InlineData(QuestionForms.LineZero, new[] { 2, -8 }, "y = 2x - 6 = 0", false)]
    public void An_expression_shows_the_answer_or_does_not(string form, int[] numbers, string expression, bool discloses) =>
        Assert.Equal((expression, discloses), (expression, Written(Asked(form, numbers), expression).Discloses));

    [Theory]
    // Sums and differences on the way in other visuals.
    [InlineData(QuestionForms.TwoDigitDifference, new[] { 70, 32 }, QuestionForms.NumberSequence, new[] { 70, 66, 62, 9 }, true)]
    [InlineData(QuestionForms.TwoDigitDifference, new[] { 70, 28 }, QuestionForms.NumberSequence, new[] { 70, 66, 62, 9 }, false)]
    [InlineData(QuestionForms.TwoDigitSum, new[] { 11, 24 }, QuestionForms.NumberSequence, new[] { 11, 14, 17, 9 }, true)]
    [InlineData(QuestionForms.Times, new[] { 8, 4 }, QuestionForms.NumberSequence, new[] { 70, 66, 62, 9 }, true)]
    [InlineData(QuestionForms.TwoDigitDifference, new[] { 25, 16 }, QuestionForms.Hypotenuse, new[] { 3, 4 }, true)]
    [InlineData(QuestionForms.TwoDigitDifference, new[] { 25, 16 }, QuestionForms.Leg, new[] { 4, 5 }, true)]
    [InlineData(QuestionForms.TwoDigitDifference, new[] { 25, 15 }, QuestionForms.Hypotenuse, new[] { 3, 4 }, false)]
    // Rectangles and products.
    [InlineData(QuestionForms.TwoDigitProduct, new[] { 12, 3 }, QuestionForms.SideArea, new[] { 12, 3 }, true)]
    [InlineData(QuestionForms.TwoDigitProduct, new[] { 12, 3 }, QuestionForms.SideArea, new[] { 3, 12 }, true)]
    [InlineData(QuestionForms.LongProduct, new[] { 25, 12 }, QuestionForms.PercentWhole, new[] { 12, 4 }, true)]
    [InlineData(QuestionForms.LongProduct, new[] { 24, 12 }, QuestionForms.PercentWhole, new[] { 12, 4 }, false)]
    [InlineData(QuestionForms.Quotient, new[] { 12, 3 }, QuestionForms.PercentWhole, new[] { 12, 30 }, true)]
    [InlineData(QuestionForms.Times, new[] { 10, 4 }, QuestionForms.PercentWhole, new[] { 12, 30 }, true)]
    [InlineData(QuestionForms.Quotient, new[] { 12, 4 }, QuestionForms.PercentWhole, new[] { 12, 30 }, false)] // never worked out
    [InlineData(QuestionForms.SideArea, new[] { 13, 14 }, QuestionForms.LongProduct, new[] { 13, 14 }, true)]
    [InlineData(QuestionForms.GridArea, new[] { 3, 4 }, QuestionForms.LongProduct, new[] { 13, 14 }, true)]
    [InlineData(QuestionForms.GridArea, new[] { 3, 5 }, QuestionForms.LongProduct, new[] { 13, 14 }, false)]
    [InlineData(QuestionForms.SideArea, new[] { 23, 4 }, QuestionForms.TwoDigitProduct, new[] { 23, 4 }, true)]
    // Parts left over when a fraction is divided by.
    [InlineData(QuestionForms.DivisionRemainder, new[] { 9, 2 }, QuestionForms.WholeByFraction, new[] { 3, 2, 3 }, true)]
    [InlineData(QuestionForms.DivisionRemainder, new[] { 9, 4 }, QuestionForms.WholeByFraction, new[] { 3, 2, 3 }, false)]
    [InlineData(QuestionForms.DivisionRemainder, new[] { 9, 2 }, QuestionForms.FractionQuotient, new[] { 3, 4, 1, 6 }, true)]
    // Divisions, in the order they are written.
    [InlineData(QuestionForms.TwoDigitQuotient, new[] { 24, 2 }, QuestionForms.TriangleArea, new[] { 6, 4 }, true)]
    [InlineData(QuestionForms.Quotient, new[] { 24, 12 }, QuestionForms.TriangleArea, new[] { 6, 4 }, false)]
    [InlineData(QuestionForms.TwoDigitQuotient, new[] { 24, 2 }, QuestionForms.PerimeterSide, new[] { 24, 5 }, true)]
    [InlineData(QuestionForms.TwoDigitQuotient, new[] { 225, 5 }, QuestionForms.TravelSpeed, new[] { 225, 5 }, true)]
    [InlineData(QuestionForms.TwoDigitQuotient, new[] { 90, 2 }, QuestionForms.TravelSpeed, new[] { 225, 5 }, true)]
    [InlineData(QuestionForms.Quotient, new[] { 6, 2 }, QuestionForms.LineZero, new[] { 2, -6 }, true)]
    [InlineData(QuestionForms.Quotient, new[] { 6, 3 }, QuestionForms.LineZero, new[] { 2, -6 }, false)]
    // 1.5 times 10, on the way to more places.
    [InlineData(QuestionForms.SimilarTriangles, new[] { 8, 10, 12 }, QuestionForms.DecimalShift, new[] { 150, 1000 }, true)]
    [InlineData(QuestionForms.SimilarTriangles, new[] { 8, 10, 12 }, QuestionForms.DecimalShift, new[] { 250, 1000 }, false)]
    // The answer over the draws, beside an equal fraction; and one part of a ratio.
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 20 }, QuestionForms.SimplifyFraction, new[] { 12, 20 }, true)]
    [InlineData(QuestionForms.ExpectedCount, new[] { 3, 2, 20 }, QuestionForms.SimplifyFraction, new[] { 8, 20 }, false)]
    [InlineData(QuestionForms.RatioShare, new[] { 1, 4, 50 }, QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, true)]
    [InlineData(QuestionForms.RatioShare, new[] { 2, 3, 50 }, QuestionForms.ExpectedCount, new[] { 3, 2, 50 }, false)]
    // The equal angles of a hexagon, 720 : 6, as a drive of 720 km in 6 hours.
    [InlineData(QuestionForms.TravelSpeed, new[] { 720, 12 }, QuestionForms.PolygonAngles, new[] { 6, 1 }, true)]
    [InlineData(QuestionForms.TravelSpeed, new[] { 600, 12 }, QuestionForms.PolygonAngles, new[] { 6, 1 }, false)]
    // The metres and kilometres of the same hour.
    [InlineData(QuestionForms.LengthUnit, new[] { 18_000, 1000, 1_000_000 }, QuestionForms.SpeedUnit, new[] { 5, 1 }, true)]
    [InlineData(QuestionForms.LengthUnit, new[] { 90, 1_000_000, 1000 }, QuestionForms.SpeedUnit, new[] { 90, 2 }, true)]
    [InlineData(QuestionForms.LengthUnit, new[] { 17_000, 1000, 1_000_000 }, QuestionForms.SpeedUnit, new[] { 5, 1 }, false)]
    [InlineData(QuestionForms.SpeedUnit, new[] { 5, 1 }, QuestionForms.LengthUnit, new[] { 18_000, 1000, 1_000_000 }, true)]
    [InlineData(QuestionForms.SpeedUnit, new[] { 90, 2 }, QuestionForms.LengthUnit, new[] { 90, 1_000_000, 1000 }, false)] // only the first line
    public void A_visual_shows_the_answer_or_does_not(string form, int[] numbers, string type, int[] shown, bool discloses) =>
        Assert.Equal((form, type, discloses), (form, type, TopicHarness.Shown(Asked(form, numbers), type, shown)));

    [Fact]
    public void The_four_parts_may_be_added_in_any_rounds()
    {
        var question = Asked(QuestionForms.LongProduct, [23, 14]);
        string[] four = ["20 \\cdot 10 = 200", "3 \\cdot 10 = 30", "20 \\cdot 4 = 80", "3 \\cdot 4 = 12"];
        Assert.True(Written(question, [.. four, "200 + 12 = 212", "30 + 80 = 110", "212 + 110 = 322"]).Discloses);
        Assert.True(Written(question, [.. four, "200 + 30 = 230", "230 + 80 = 310", "310 + 12 = 322"]).Discloses);
        Assert.False(Written(question, [.. four, "200 + 12 = 212", "212 + 110 = 322"]).Discloses); // where 110 comes from is not shown
        Assert.False(Written(question, [.. four, "200 + 12 = 212", "30 + 80 = 110"]).Discloses);
        Assert.False(Written(question, [.. four.Skip(1), "200 + 12 = 212", "30 + 80 = 110", "212 + 110 = 322"]).Discloses);
    }

    [Fact]
    public void What_is_written_comes_before_a_visual()
    {
        var facts = new LessonFacts([new LessonExpression("17 = 3 \\cdot 5 + 2")], [new LessonVisual(QuestionForms.DivisionRemainder, new Dictionary<string, int> { ["a"] = 17, ["b"] = 5 })]);
        Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(facts, Asked(QuestionForms.DivisionRemainder, [17, 5])).Where);
        Assert.Equal(DisclosureSource.Visual, LessonDisclosure.For(facts with { Expressions = [] }, Asked(QuestionForms.DivisionRemainder, [17, 5])).Where);
        var share = new LessonFacts([new LessonExpression("3 \\cdot 4 = 12")], [new LessonVisual(QuestionForms.SimplifyFraction, new Dictionary<string, int> { ["a"] = 12, ["b"] = 20 })]);
        Assert.Equal(DisclosureSource.Expression, LessonDisclosure.For(share, Asked(QuestionForms.ExpectedCount, [3, 2, 20])).Where);
        Assert.Equal(DisclosureSource.Expression, Written(Asked(QuestionForms.SpeedUnit, [5, 1]), "5 \\cdot 3.6 = 18/1").Where);
    }

    [Fact]
    public void An_equation_ends_where_the_next_begins()
    {
        var question = Asked(QuestionForms.LineZero, [2, -6]);
        Assert.True(Written(question, "y = 2x - 6 = 0", "2x = 6", "x = 3").Discloses);
        Assert.True(Written(question, "0 = 2x - 6 = y", "2x = 6", "x = 3").Discloses);
        Assert.True(Written(question, "0 = 2x - 6", "x = 3").Discloses);
        Assert.False(Written(question, "2x - 6 = 0", "12 = 3(x + 1)", "x = 3").Discloses);
        Assert.False(Written(question, "y = 2x - 6 = 0", "2x = 6").Discloses);
    }
}
