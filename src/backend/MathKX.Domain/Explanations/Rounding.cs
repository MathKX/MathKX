using MathKX.Domain.Validators;

namespace MathKX.Domain.Explanations;

/// <summary>
/// Rounding (specs/026 FR-001, FR-002): <c>a</c> rounded to the nearest ten or hundred, the place <c>b</c>, with
/// <c>b &lt; a ≤ 999</c> and <c>a</c> no multiple of <c>b</c>, so there is something to round. A number exactly halfway
/// rounds up. At most 2 · 999 questions, a pool the service covers within its seeds.
/// </summary>
public static class Rounding
{
    public const int MaxNumber = 999;

    /// <summary>The places: 10¹ and 10², as the generator's <c>digits</c> 1 and 2.</summary>
    public static int Place(int digits) => digits == 1 ? 10 : digits == 2 ? 100 : 0;

    /// <summary>Whether the numbers make a question.</summary>
    public static bool Supports(int a, int place) => place is 10 or 100 && a > place && a <= MaxNumber && a % place != 0;

    public static int Lower(int a, int place) => a / place * place;

    public static int Upper(int a, int place) => Lower(a, place) + place;

    public static int Half(int a, int place) => Lower(a, place) + (place / 2);

    /// <summary>The nearest multiple of the place, halfway rounding up.</summary>
    public static int Round(int a, int place) => a - Lower(a, place) >= place / 2 ? Upper(a, place) : Lower(a, place);

    /// <summary>
    /// The code of a wrong answer (specs/026 FR-004): rounded down from exactly halfway; rounded to the nearest ten first
    /// and then that to the nearest hundred, as 349 to 350 to 400; the other neighbour; or the other place.
    /// </summary>
    public static string Slip(int a, int place, long v)
    {
        var lower = Lower(a, place);
        var upper = Upper(a, place);
        if (a - lower == place / 2 && v == lower)
        {
            return "half";
        }

        if (place == 100 && v == Round(Round(a, 10), 100))
        {
            return "chained";
        }

        if (v == lower || v == upper)
        {
            return "wrongWay";
        }

        return v == Round(a, place == 10 ? 100 : 10) ? "place" : "generic";
    }
}
