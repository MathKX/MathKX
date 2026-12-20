namespace MathKX.Domain.Explanations;

/// <summary>
/// The distance from a speed and a time (specs/052 FR-001, FR-002): a car drives at <c>a</c> km/h for <c>b</c> hours,
/// and the question asks how far it goes. <c>a</c> is a whole number of fives of kilometres an hour from
/// <see cref="MinSpeed"/> to <see cref="MaxSpeed"/>; <c>b</c> is a whole number of hours from 2 to <see cref="MaxHours"/>.
/// The answer, <c>a · b</c>, is then larger than every number the working shows before its last step: the speed, the
/// hours, and each hour's mark.
/// </summary>
public static class Distance
{
    public const int MinSpeed = 20;
    public const int MaxSpeed = 120;
    public const int MaxHours = 8;

    public static bool Supports(int a, int b) =>
        a is >= MinSpeed and <= MaxSpeed && a % 5 == 0 && b is >= 2 and <= MaxHours;

    /// <summary>The distance: the kilometres of one hour, as many times as there are hours.</summary>
    public static int Answer(int a, int b) => a * b;

    /// <summary>
    /// The code of a wrong answer (specs/052 FR-001), by what the answer is, not by how it was reached: the speed and the
    /// hours added; the speed itself, the distance of one hour; or the speed shared by the hours.
    /// </summary>
    public static string Slip(int a, int b, long v)
    {
        if (v == a + b)
        {
            return "added";
        }

        if (v == a)
        {
            return "speed";
        }

        if (a % b == 0 && v == a / b)
        {
            return "divided";
        }

        return "generic";
    }
}
