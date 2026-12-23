using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A fraction divided by a whole number over the service (specs/074): questions, answers, steps, and visuals.</summary>
public sealed class FractionShareContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.dividing-fractions-by-whole-numbers.fraction-share-small"; // seed 5 asks 6/7 : 3
    private const string Medium = "numbers.dividing-fractions-by-whole-numbers.fraction-share-medium"; // seed 1 asks 1/9 : 5
    private const string Large = "numbers.dividing-fractions-by-whole-numbers.fraction-share-large"; // seed 1 asks 2/3 : 4

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, 5, "6/7 : 3 = ?", 6, 7, 3, 2, 7)]
    [InlineData(Medium, 1, "1/9 : 5 = ?", 1, 9, 5, 1, 45)]
    [InlineData(Large, 1, "2/3 : 4 = ?", 2, 3, 4, 2, 12)]
    public async Task An_instance_carries_the_numbers_and_its_answer_is_asked_for_separately(string definition, int seed, string prompt, int a, int b, int c, int top, int bottom)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("fraction-share", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", top, bottom), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("2/12", "correct", "fshare.correct")]
    [InlineData("1/6", "correct", "fshare.correct")]
    [InlineData("2", "incorrect", "fshare.count")]
    [InlineData("8/3", "incorrect", "fshare.multiplied")]
    [InlineData("8/12", "incorrect", "fshare.same")]
    [InlineData("-2/3", "incorrect", "fshare.subtracted")]
    [InlineData("2/7", "incorrect", "fshare.added")]
    [InlineData("6", "incorrect", "fshare.flipped")]
    [InlineData("1/5", "incorrect", "fshare.generic")]
    [InlineData("0,5/3", "invalid-response", "invalid.notAFraction")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "1" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_parts_and_names_the_quotient_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/1/steps/help/0");
        Assert.Equal(("shared-grid", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Large}/1/1/steps/help/1")).GetProperty("visual");
        Assert.Equal(12, cut.GetProperty("all").GetInt32());
        Assert.False(cut.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/1/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(("2/12", "1/6"), (closing.GetProperty("visual").GetProperty("x").GetString(), closing.GetProperty("visual").GetProperty("lowest").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/fraction-share?a=6&b=7&c=3")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((7, 6, 3, 2, 2), (solved.GetProperty("columns").GetInt32(), solved.GetProperty("shaded").GetInt32(), solved.GetProperty("shares").GetInt32(), solved.GetProperty("group").GetInt32(), solved.GetProperty("taken").GetInt32()));
        Assert.Equal("2/7", solved.GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("fraction-share?a=1&b=2&c=2")]
    [InlineData("fraction-share?a=4&b=5&c=2")]
    [InlineData("fraction-share?a=2&b=4&c=3")]
    [InlineData("fraction-share?a=3&b=4&c=6")]
    [InlineData("fraction-share?a=3&b=11&c=2")]
    [InlineData("fraction-share?a=3&b=4&c=2&d=1")]
    [InlineData("fraction-share?a=3&b=4")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
