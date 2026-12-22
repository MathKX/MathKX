using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A fraction as a mixed number over the service (specs/071): questions, answers, steps, and visuals.</summary>
public sealed class FractionMixedContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.fractions-as-mixed-numbers.fraction-mixed-small"; // seed 1 asks 15/8
    private const string Medium = "numbers.fractions-as-mixed-numbers.fraction-mixed-medium"; // seed 2 asks 12/5
    private const string Large = "numbers.fractions-as-mixed-numbers.fraction-mixed-large"; // seed 4 asks 47/10

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "15/8 = ?", 15, 8, 1, 7)]
    [InlineData(Medium, "2", "12/5 = ?", 12, 5, 2, 2)]
    [InlineData(Large, "4", "47/10 = ?", 47, 10, 4, 7)]
    public async Task An_instance_carries_the_fraction_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int wholes, int top)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("fraction-mixed", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("mixed", wholes, top, b), (answer.GetProperty("kind").GetString(), answer.GetProperty("wholes").GetInt32(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("4 7/10", "correct", "fmix.correct")]
    [InlineData("4 14/20", "correct", "fmix.correct")]
    [InlineData("3 17/10", "incorrect", "fmix.improper")]
    [InlineData("7/10", "incorrect", "fmix.rest")]
    [InlineData("4", "incorrect", "fmix.wholes")]
    [InlineData("7 4/10", "incorrect", "fmix.swapped")]
    [InlineData("4 7/47", "incorrect", "fmix.parts")]
    [InlineData("4 3/10", "incorrect", "fmix.remainder")]
    [InlineData("5 7/10", "incorrect", "fmix.count")]
    [InlineData("1/2", "incorrect", "fmix.generic")]
    [InlineData("47/10", "invalid-response", "invalid.notAMixedNumber")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "4" }, artifact = new { kind = "mixed", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_counts_the_full_bars_and_names_the_mixed_number_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/2/steps/help/0");
        Assert.Equal(("whole-bars", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Medium}/1/2/steps/help/1")).GetProperty("visual");
        Assert.Equal(10, cut.GetProperty("taken").GetInt32());
        Assert.False(cut.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Medium}/1/2/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal(("12/5", 12, "2\u00a02/5"), (solved.GetProperty("fraction").GetString(), solved.GetProperty("coloured").GetInt32(), solved.GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/fraction-mixed?a=11&b=4")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((11, 4, 2, 3, 8), (solved.GetProperty("coloured").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("wholes").GetInt32(), solved.GetProperty("top").GetInt32(), solved.GetProperty("taken").GetInt32()));
        Assert.Equal(("11/4", "2\u00a03/4"), (solved.GetProperty("fraction").GetString(), solved.GetProperty("x").GetString()));
    }

    [Theory]
    [InlineData("fraction-mixed?a=10&b=4")]
    [InlineData("fraction-mixed?a=27&b=4")]
    [InlineData("fraction-mixed?a=23&b=11")]
    [InlineData("fraction-mixed?a=3&b=4")]
    [InlineData("fraction-mixed?a=11&b=4&c=1")]
    [InlineData("fraction-mixed?a=11")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
