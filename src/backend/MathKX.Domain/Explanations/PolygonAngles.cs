namespace MathKX.Domain.Explanations;

/// <summary>
/// The angles of a polygon (specs/102 FR-001, FR-002): lines from one corner split a polygon with <c>a</c> sides into two fewer
/// triangles than sides, and the angles of each make 180 degrees. The question, <c>b</c>, asks for all the angles together, for each of
/// equal ones, or for the last when the others make <c>b</c> degrees.
/// </summary>
public static class PolygonAngles
{
    public const int AskSum = 0;
    public const int AskEach = 1;
    public const int MinSides = 4;
    public const int MaxSides = 12;
    public const int MaxKnown = 1040;
    private const int MaxSidesOfLast = 8;
    private const int Triangle = 180;
    private const int Turn = 360;

    public static bool Supports(int a, int b) => a is >= MinSides and <= MaxSides && b switch
    {
        AskSum => true,
        AskEach => a > MinSides && Turn % a == 0,
        _ => a <= MaxSidesOfLast && b % 5 == 0 && Sum(a) - (long)b is >= 40 and <= 170 and var last && last * a != Sum(a),
    };

    public static int Triangles(int a) => a - 2;

    public static int Sum(int a) => Triangles(a) * Triangle;

    public static int Answer(int a, int b) => b switch
    {
        AskSum => Sum(a),
        AskEach => Sum(a) / a,
        _ => Sum(a) - b,
    };

    /// <summary>
    /// The code of a wrong answer (specs/102 FR-001): how many <c>triangles</c> there are; all the angles together, <c>sum</c>, or those
    /// <c>known</c>, where one is asked for; 360 degrees shared among the angles, <c>outside</c>, or 360 degrees for all of them,
    /// <c>turn</c>; as many triangles as sides, <c>all</c>, or one too many or too few, <c>count</c>; or the size the last angle would
    /// have if all were equal, <c>even</c>.
    /// </summary>
    public static string Slip(int a, int b, long value)
    {
        // What the answer would be if all the angles made another number of degrees.
        bool From(int sum) => b switch
        {
            AskSum => value == sum,
            AskEach => value * a == sum,
            _ => value == sum - b,
        };
        return value == Triangles(a) ? "triangles"
            : b != AskSum && value == Sum(a) ? "sum"
            : b > AskEach && value == b ? "known"
            : b == AskEach && From(Turn) ? "outside"
            : b == AskSum && value == Turn ? "turn"
            : From(a * Triangle) ? "all"
            : From(Sum(a) + Triangle) || From(Sum(a) - Triangle) ? "count"
            : b > AskEach && value * a == Sum(a) ? "even"
            : "generic";
    }
}
