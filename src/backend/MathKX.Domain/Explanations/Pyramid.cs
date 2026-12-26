namespace MathKX.Domain.Explanations;

/// <summary>
/// The volume of a pyramid (specs/107 FR-001, FR-002): it stands on a rectangle <c>a</c> long and <c>b</c> wide, no wider than it is long,
/// and is <c>c</c> high, in whole centimetres. The volume, a third of the box around it, is whole, and is not the sum of the three
/// lengths, which is one of the slips. The height is over 3, so that the area of the base is never the answer.
/// </summary>
public static class Pyramid
{
    public const int MaxSide = 10;
    public const int MaxHeight = 12;
    private const int MinSide = 2;
    private const int MinHeight = 4;

    public static bool Supports(int a, int b, int c) =>
        a is >= MinSide and <= MaxSide && b >= MinSide && b <= a && c is >= MinHeight and <= MaxHeight
        && Box(a, b, c) % 3 == 0 && Answer(a, b, c) != a + b + c;

    /// <summary>0 for a square base and 1 for a longer one, both with a height that 3 divides; 2 for any other height.</summary>
    public static int Kind(int a, int b, int c) => c % 3 != 0 ? 2 : a == b ? 0 : 1;

    public static int Base(int a, int b) => a * b;

    /// <summary>The volume of the box with the same base and height.</summary>
    public static int Box(int a, int b, int c) => a * b * c;

    public static int Answer(int a, int b, int c) => Box(a, b, c) / 3;

    /// <summary>
    /// The code of a wrong answer (specs/107 FR-001), by its value: the whole <c>box</c>; <c>half</c> of it; the area of the <c>base</c>; or
    /// the three lengths <c>added</c>.
    /// </summary>
    public static string Slip(int a, int b, int c, long value) =>
        value == Box(a, b, c) ? "box"
        : value * 2 == Box(a, b, c) ? "half"
        : value == Base(a, b) ? "base"
        : value == a + b + c ? "added"
        : "generic";

    /// <summary>The products of two numbers that give the volume when one of the numbers has been divided by 3 first: 24 · 3, 8 · 9, 18 · 4.</summary>
    public static IEnumerable<(int One, int Other)> LastProducts(int a, int b, int c) =>
        from pair in new[] { (One: a * b, Other: c), (One: a * c, Other: b), (One: b * c, Other: a) }
        from product in new[] { (pair.One, By: pair.Other), (pair.Other, By: pair.One) }
        where product.Item1 % 3 == 0
        select (product.Item1 / 3, product.By);

    /// <summary>
    /// Whether the numbers of a calculation are those of this volume (specs/107 FR-004): the three lengths, some of them perhaps already
    /// multiplied, and a 3; or the same with one of them already divided by 3. A 1, as in one third, changes nothing.
    /// </summary>
    public static bool Worked(int a, int b, int c, IEnumerable<decimal> numbers)
    {
        decimal[] written = [.. numbers.Where(n => n != 1).Order()];
        decimal[][] groups = [[a, b, c], [a * b, c], [a * c, b], [b * c, a], [Box(a, b, c)]];
        return groups.Any(group => written.SequenceEqual(group.Append(3).Order())
            || (group.Length > 1 && group.Where((_, i) => written.SequenceEqual(group.Select((n, j) => j == i ? n / 3 : n).Where(n => n != 1).Order())).Any()));
    }
}
