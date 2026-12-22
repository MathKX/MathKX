using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A mixed number as a fraction over the service (specs/070): questions, answers, steps, and visuals.</summary>
public sealed class MixedFractionContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.mixed-numbers-as-fractions.mixed-fraction-small"; // seed 3 asks 1 3/7
    private const string Medium = "numbers.mixed-numbers-as-fractions.mixed-fraction-medium"; // seed 2 asks 2 2/5
    private const string Large = "numbers.mixed-numbers-as-fractions.mixed-fraction-large"; // seed 4 asks 4 7/10

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "3", "1\u00a03/7 = ?", 1, 3, 7, 10)]
    [InlineData(Medium, "2", "2\u00a02/5 = ?", 2, 2, 5, 12)]
    [InlineData(Large, "4", "4\u00a07/10 = ?", 4, 7, 10, 47)]
    public async Task An_instance_carries_the_mixed_number_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int top)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("mixed-fraction", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", top, c), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("47/10", "correct", "mixed.correct")]
    [InlineData("94/20", "correct", "mixed.correct")]
    [InlineData("47", "incorrect", "mixed.count")]
    [InlineData("7/10", "incorrect", "mixed.rest")]
    [InlineData("11/10", "incorrect", "mixed.added")]
    [InlineData("28/10", "incorrect", "mixed.multiplied")]
    [InlineData("40/10", "incorrect", "mixed.wholes")]
    [InlineData("10/47", "incorrect", "mixed.flipped")]
    [InlineData("1/2", "incorrect", "mixed.generic")]
    [InlineData("4 7/10", "invalid-response", "invalid.notAFraction")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "4" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_bars_and_names_the_fraction_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/2/steps/help/0");
        Assert.Equal(("mixed-bars", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Medium}/1/2/steps/help/1")).GetProperty("visual");
        Assert.Equal(5, cut.GetProperty("cells").GetInt32());
        Assert.False(cut.TryGetProperty("x", out _) || cut.TryGetProperty("count", out _));
        var closing = await Get($"/api/instances/{Medium}/1/2/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal(("2\u00a02/5", 12, "12/5"), (solved.GetProperty("mixed").GetString(), solved.GetProperty("count").GetInt32(), solved.GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/mixed-fraction?a=2&b=3&c=4")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((2, 3, 4, 4, 11), (solved.GetProperty("wholes").GetInt32(), solved.GetProperty("top").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("cells").GetInt32(), solved.GetProperty("count").GetInt32()));
        Assert.Equal(("2\u00a03/4", "11/4"), (solved.GetProperty("mixed").GetString(), solved.GetProperty("x").GetString()));
    }

    [Theory]
    [InlineData("mixed-fraction?a=2&b=2&c=4")]
    [InlineData("mixed-fraction?a=6&b=3&c=4")]
    [InlineData("mixed-fraction?a=2&b=1&c=11")]
    [InlineData("mixed-fraction?a=0&b=3&c=4")]
    [InlineData("mixed-fraction?a=2&b=3&c=4&d=1")]
    [InlineData("mixed-fraction?a=2&b=3")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
