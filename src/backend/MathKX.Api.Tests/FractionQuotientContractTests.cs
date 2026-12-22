using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A fraction divided by a fraction over the service (specs/060): questions, answers, steps, and visuals.</summary>
public sealed class FractionQuotientContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.dividing-fractions.fraction-quotient-small"; // seed 1 asks 4/5 : 3/5
    private const string Medium = "numbers.dividing-fractions.fraction-quotient-medium"; // seed 13 asks 7/8 : 3/4, seed 6 asks 1/2 : 3/4
    private const string Large = "numbers.dividing-fractions.fraction-quotient-large"; // seed 4 asks 3/5 : 2/3, seed 35 asks 5/6 : 3/8

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "4/5 : 3/5", 4, 5, 3, 5, 4, 3)]
    [InlineData(Medium, "13", "7/8 : 3/4", 7, 8, 3, 4, 7, 6)]
    [InlineData(Large, "4", "3/5 : 2/3", 3, 5, 2, 3, 9, 10)]
    [InlineData(Large, "35", "5/6 : 3/8", 5, 6, 3, 8, 20, 9)]
    public async Task An_instance_carries_both_fractions_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int d, int top, int bottom)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("fraction-quotient", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", top, bottom), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Fact]
    public async Task A_whole_answer_has_no_denominator()
    {
        // The first seed that asks 6/7 : 2/7.
        for (var seed = 1; seed < 400; seed++)
        {
            if ((await Get($"/api/instances/{Small}/1/{seed}")).GetProperty("prompt").GetString() != "6/7 : 2/7")
            {
                continue;
            }

            var answer = (await Get($"/api/instances/{Small}/1/{seed}/answer")).GetProperty("answer");
            Assert.Equal(3, answer.GetProperty("value").GetInt32());
            Assert.False(answer.TryGetProperty("denominator", out var denominator) && denominator.ValueKind != JsonValueKind.Null);
            return;
        }

        Assert.Fail("no seed asks 6/7 : 2/7");
    }

    [Theory]
    [InlineData("20/9", "correct", "fquot.correct")]
    [InlineData("40/18", "correct", "fquot.correct")]
    [InlineData("15/48", "incorrect", "fquot.product")]
    [InlineData("9/20", "incorrect", "fquot.flipped")]
    [InlineData("5/3", "incorrect", "fquot.numerators")]
    [InlineData("20/216", "incorrect", "fquot.kept")]
    [InlineData("2", "incorrect", "fquot.generic")]
    [InlineData("20/0", "invalid-response", "invalid.zeroDenominator")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "35" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_bars_alike_and_names_the_quotient_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/35/steps/help/0");
        Assert.Equal(("quotient-bars", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Large}/1/35/steps/help/1")).GetProperty("visual");
        Assert.Equal((24, 20, 9), (cut.GetProperty("firstParts").GetInt32(), cut.GetProperty("first").GetInt32(), cut.GetProperty("second").GetInt32()));
        Assert.False(cut.TryGetProperty("x", out _) || cut.TryGetProperty("times", out _));
        var closing = await Get($"/api/instances/{Large}/1/35/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal((2, 2, "20/9"), (closing.GetProperty("visual").GetProperty("times").GetInt32(), closing.GetProperty("visual").GetProperty("rest").GetInt32(), closing.GetProperty("visual").GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/fraction-quotient?a=6&b=7&c=2&d=7")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal("3", steps[2].GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("fraction-quotient?a=3&b=4&c=1&d=8")]
    [InlineData("fraction-quotient?a=2&b=5&c=3&d=8")]
    [InlineData("fraction-quotient?a=3&b=4&c=2")]
    public async Task Fractions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
