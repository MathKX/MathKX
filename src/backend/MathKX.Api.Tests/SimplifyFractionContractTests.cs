using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A fraction in lowest terms over the service (specs/072): questions, answers, steps, and visuals.</summary>
public sealed class SimplifyFractionContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.simplifying-fractions.simplify-small"; // seed 1 asks 8/18
    private const string Medium = "numbers.simplifying-fractions.simplify-medium"; // seed 2 asks 12/30
    private const string Large = "numbers.simplifying-fractions.simplify-large"; // seed 5 asks 8/24

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "8/18 = ?", 8, 18, 4, 9)]
    [InlineData(Medium, "2", "12/30 = ?", 12, 30, 2, 5)]
    [InlineData(Large, "5", "8/24 = ?", 8, 24, 1, 3)]
    public async Task An_instance_carries_the_fraction_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int top, int bottom)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("simplify-fraction", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", top, bottom), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("2/5", "correct", "simp.correct")]
    [InlineData("4/10", "incorrect", "simp.partly")]
    [InlineData("12/30", "incorrect", "simp.kept")]
    [InlineData("6", "incorrect", "simp.factor")]
    [InlineData("2/30", "incorrect", "simp.oneSide")]
    [InlineData("5/2", "incorrect", "simp.flipped")]
    [InlineData("6/10", "incorrect", "simp.different")]
    [InlineData("6/24", "incorrect", "simp.subtracted")]
    [InlineData("1/3", "incorrect", "simp.generic")]
    [InlineData("2/0", "invalid-response", "invalid.zeroDenominator")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "2" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_gathers_the_parts_and_names_the_answer_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/2/steps/help/0");
        Assert.Equal(("joined-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Medium}/1/2/steps/help/1")).GetProperty("visual");
        Assert.Equal(6, cut.GetProperty("group").GetInt32());
        Assert.False(cut.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Medium}/1/2/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal(("12/30", 12, "2/5"), (solved.GetProperty("fraction").GetString(), solved.GetProperty("coloured").GetInt32(), solved.GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/simplify-fraction?a=8&b=12")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((8, 12, 4, 2, 3), (solved.GetProperty("coloured").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("group").GetInt32(), solved.GetProperty("top").GetInt32(), solved.GetProperty("bottom").GetInt32()));
        Assert.Equal(("8/12", "2/3"), (solved.GetProperty("fraction").GetString(), solved.GetProperty("x").GetString()));
    }

    [Theory]
    [InlineData("simplify-fraction?a=3&b=4")]
    [InlineData("simplify-fraction?a=2&b=38")]
    [InlineData("simplify-fraction?a=13&b=26")]
    [InlineData("simplify-fraction?a=6&b=4")]
    [InlineData("simplify-fraction?a=8&b=12&c=1")]
    [InlineData("simplify-fraction?a=8")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
