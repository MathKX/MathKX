namespace MathKX.Domain.Explanations;

/// <summary>The rectangles the questions and figures use (specs/018 FR-002).</summary>
public static class RectangleFigure
{
    /// <summary>The most squares a grid has each way, which a phone can still show.</summary>
    public const int GridMax = 10;

    /// <summary>The longest side in cm.</summary>
    public const int SideMax = 20;

    public static bool OnGrid(int width, int height) => width is >= 1 and <= GridMax && height is >= 1 and <= GridMax;

    public static bool WithSides(int width, int height) => width is >= 1 and <= SideMax && height is >= 1 and <= SideMax;

    public static long Perimeter(int width, int height) => 2L * (width + height);

    public static long Area(int width, int height) => (long)width * height;
}

/// <summary>
/// An L-shape on a grid (specs/018 FR-001, FR-002): a rectangle <c>a</c> wide and <c>b</c> high with a rectangle <c>c</c>
/// wide and <c>d</c> high cut from its top right corner.
/// </summary>
public static class LShapeFigure
{
    public const int Min = 3;

    public static bool Supports(int a, int b, int c, int d) =>
        a is >= Min and <= RectangleFigure.GridMax && b is >= Min and <= RectangleFigure.GridMax && c >= 1 && c < a && d >= 1 && d < b;

    public static long Area(int a, int b, int c, int d) => ((long)a * b) - ((long)c * d);

    /// <summary>The rectangles the steps cut it into: the bottom one, <c>a</c> by <c>b − d</c>, and the top one, <c>a − c</c> by <c>d</c>.</summary>
    public static ((int Width, int Height) Bottom, (int Width, int Height) Top) Cut(int a, int b, int c, int d) => ((a, b - d), (a - c, d));

    /// <summary>The other cut, upright: the left rectangle, <c>a − c</c> by <c>b</c>, and the right one, <c>c</c> by <c>b − d</c>.</summary>
    public static ((int Width, int Height) Left, (int Width, int Height) Right) UprightCut(int a, int b, int c, int d) => ((a - c, b), (c, b - d));

    /// <summary>The six sides, from the bottom left corner to the right: the bottom, the right, the cut's two sides, the top, and the left.</summary>
    public static int[] Sides(int a, int b, int c, int d) => [a, b - d, c, d, a - c, b];
}

/// <summary>One state of a rectangle explorer: the rectangle, its perimeter, and its area.</summary>
public sealed record RectangleState(int Width, int Height, int Perimeter, int Area);

/// <summary>
/// The lesson's explorers for perimeter and area (specs/018 FR-007): the learner changes a rectangle on a grid one square
/// at a time, and the domain supplies every value, so the app computes no mathematics.
/// </summary>
public static class RectangleExplorer
{
    public static bool Supports(int width, int height) => RectangleFigure.OnGrid(width, height);

    public static IReadOnlyList<RectangleState> States() =>
        (from width in Enumerable.Range(1, RectangleFigure.GridMax)
         from height in Enumerable.Range(1, RectangleFigure.GridMax)
         select new RectangleState(width, height, (int)RectangleFigure.Perimeter(width, height), (int)RectangleFigure.Area(width, height))).ToList();
}
