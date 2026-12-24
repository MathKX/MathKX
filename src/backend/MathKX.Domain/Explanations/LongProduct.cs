namespace MathKX.Domain.Explanations;

/// <summary>
/// Multiplying two two-digit numbers (specs/100 FR-001, FR-002): both are split into tens and ones, which gives four parts to add:
/// <c>23 · 14 = 200 + 30 + 80 + 12</c>.
/// </summary>
public static class LongProduct
{
    public const int Max = 99;
    private const int Ten = 10;
    private const int Hundred = 100;

    public static bool Supports(int a, int b) => HasBoth(a) && HasBoth(b);

    /// <summary>The tens and the ones of <c>a</c>, <c>m</c> and <c>n</c>, and of <c>b</c>, <c>k</c> and <c>l</c>: 20, 3, 10, and 4 for 23 · 14.</summary>
    public static (int M, int N, int K, int L) Split(int a, int b) => (a - (a % Ten), a % Ten, b - (b % Ten), b % Ten);

    /// <summary>
    /// The code of a wrong answer (specs/100 FR-001): the numbers <c>added</c>; only the tens times the tens and the ones times the ones,
    /// as 212 for 23 · 14, <c>corners</c>; the tens of <c>b</c> taken as ones, as 115, <c>place</c>; one, two, or three of the four parts
    /// left out, <c>part</c>; a zero too few in the tens times the tens, as 142, <c>zeros</c>; or an answer 10 or 100 off, <c>sum</c>.
    /// </summary>
    public static string Slip(int a, int b, long value)
    {
        var (x, (m, n, k, l)) = (a * b, Split(a, b));
        int[] parts = [m * k, n * k, m * l, n * l];
        return value == a + b ? "added"
            : value == parts[0] + parts[3] ? "corners"
            : value == a * k ? "part" // the tens of b alone, which for 19 is also 1 + 9 times a
            : value == a * ((k / Ten) + l) ? "place"
            : Enumerable.Range(1, 14).Any(kept => value == parts.Where((_, i) => (kept >> i & 1) == 1).Sum()) ? "part"
            : value == x - parts[0] + (parts[0] / Ten) ? "zeros"
            : Math.Abs(value - x) is Ten or Hundred ? "sum"
            : "generic";
    }

    private static bool HasBoth(int n) => n is > Ten and <= Max && n % Ten != 0;
}
