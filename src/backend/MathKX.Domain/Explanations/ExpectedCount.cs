namespace MathKX.Domain.Explanations;

/// <summary>
/// Expected numbers (specs/101 FR-001, FR-002): a bag holds <c>a</c> red and <c>b</c> blue balls, and a ball is drawn and put back
/// <c>c</c> times. As large a share of the draws as of the balls can be expected to be red: 30 of 50 with 3 red and 2 blue.
/// </summary>
public static class ExpectedCount
{
    public const int MaxColour = Probability.MaxTotal - Probability.MinBalls;
    public const int MinDraws = 20;
    public const int MaxDraws = 300;
    private const int Ten = 10;

    /// <summary>A bag as in the topic on probability, not equally many of each, and whole tens of draws that make at least two for each ball.</summary>
    public static bool Supports(int a, int b, int c) =>
        a != b && Probability.Supports(a, b) && c is >= MinDraws and <= MaxDraws && c % Ten == 0 && c % (a + b) == 0 && c >= 2 * (a + b);

    /// <summary>How many draws there are for each ball.</summary>
    public static int Each(int a, int b, int c) => c / (a + b);

    public static int Answer(int a, int b, int c) => a * Each(a, b, c);

    /// <summary>
    /// The code of a wrong answer (specs/101 FR-001): how many can be expected of the <c>other</c> colour; the draws for one ball,
    /// <c>part</c>; <c>half</c> of the draws; the draws <c>times</c> the red balls; the draws shared among the blue balls instead of all,
    /// <c>toOther</c>; or the red <c>balls</c> themselves.
    /// </summary>
    public static string Slip(int a, int b, int c, long value) =>
        value == b * Each(a, b, c) ? "other"
        : value == Each(a, b, c) ? "part"
        : value * 2 == c ? "half"
        : value == a * c ? "times"
        : (Int128)value * b == a * c ? "toOther"
        : value == a ? "balls"
        : "generic";
}
