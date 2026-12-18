namespace MathKX.Domain.Explanations;

/// <summary>
/// <c>ax + c = b</c> with negative numbers (specs/023 FR-001, FR-002): <c>a</c> from −10 to 10, <c>c</c> from −20 to 20,
/// and <c>x</c> from −10 to 10, so every line of the working fits a phone. <c>a</c> and <c>x</c> are not 0, there is
/// something to undo, and a negative number is in the equation or its answer, or it is a question for specs/011.
/// </summary>
public static class SignedEquation
{
    public const int MaxFactor = 10;

    public const int MaxAddend = 20;

    public const int MaxUnknown = 10;

    /// <summary>Whether <c>ax + c = b</c> is a question for this form; <see cref="Solve"/> then gives its whole answer.</summary>
    public static bool Supports(int a, int c, int b)
    {
        if (a == 0 || a < -MaxFactor || a > MaxFactor || c < -MaxAddend || c > MaxAddend || (a == 1 && c == 0))
        {
            return false;
        }

        var rest = (long)b - c;
        if (rest % a != 0)
        {
            return false;
        }

        var x = rest / a;
        return x != 0 && Math.Abs(x) <= MaxUnknown && (a < 0 || c < 0 || x < 0 || b < 0);
    }

    public static int Solve(int a, int c, int b) => (int)(((long)b - c) / a);
}
