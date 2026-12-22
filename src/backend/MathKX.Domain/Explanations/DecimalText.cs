using System.Globalization;

namespace MathKX.Domain.Explanations;

/// <summary>
/// A decimal in running text (specs/061): the service always writes a point, as <c>1.25</c>, and the learner app sets the
/// decimal mark of the language. A whole number has no point.
/// </summary>
public static class DecimalText
{
    /// <summary>A number with the decimals it was read with: 0,550 is <c>0.550</c>.</summary>
    public static string Written(decimal number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>A number of hundredths without needless zeros: 30 is <c>0.3</c>, 125 is <c>1.25</c>, and 100 is <c>1</c>.</summary>
    public static string OfHundredths(int n) => (n / 100m).ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>A number of hundredths with the decimals given: 30 with two is <c>0.30</c>.</summary>
    public static string OfHundredths(int n, int places) => (n / 100m).ToString($"F{places}", CultureInfo.InvariantCulture);
}
