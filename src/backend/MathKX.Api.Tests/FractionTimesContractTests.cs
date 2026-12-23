using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A whole number times a fraction over the service (specs/073): questions, answers, steps, and visuals.</summary>
public sealed class FractionTimesContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.fractions-times-whole-numbers.fraction-times-small"; // seed 1 asks 5 · 1/7
    private const string Medium = "numbers.fractions-times-whole-numbers.fraction-times-medium"; // seed 1 asks 3 · 5/9
    private const string Large = "numbers.fractions-times-whole-numbers.fraction-times-large"; // seed 1 asks 4 · 3/7

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "5 · 1/7 = ?", 5, 1, 7)]
    [InlineData(Medium, "3 · 5/9 = ?", 3, 5, 9)]
    [InlineData(Large, "4 · 3/7 = ?", 4, 3, 7)]
    public async Task An_instance_carries_the_numbers_and_its_answer_is_asked_for_separately(string definition, string prompt, int a, int b, int c)
    {
        var root = await Get($"/api/instances/{definition}/1/1");
        Assert.Equal(("fraction-times", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/1/answer")).GetProperty("answer");
        Assert.Equal(("fraction", a * b, c), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("12/7", "correct", "ftimes.correct")]
    [InlineData("24/14", "correct", "ftimes.correct")]
    [InlineData("12", "incorrect", "ftimes.count")]
    [InlineData("12/28", "incorrect", "ftimes.both")]
    [InlineData("3/28", "incorrect", "ftimes.denominator")]
    [InlineData("7/7", "incorrect", "ftimes.added")]
    [InlineData("31/7", "incorrect", "ftimes.sum")]
    [InlineData("7/12", "incorrect", "ftimes.flipped")]
    [InlineData("1/2", "incorrect", "ftimes.generic")]
    [InlineData("1 5/7", "invalid-response", "invalid.notAFraction")]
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
    public async Task The_help_counts_the_parts_and_names_the_product_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/1/steps/help/0");
        Assert.Equal(("repeated-bars", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var counted = (await Get($"/api/instances/{Large}/1/1/steps/help/1")).GetProperty("visual");
        Assert.Equal([3, 6, 9, 12], counted.GetProperty("counts").EnumerateArray().Select(n => n.GetInt32()));
        Assert.False(counted.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/1/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal("12/7", closing.GetProperty("visual").GetProperty("x").GetString());
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/fraction-times?a=4&b=3&c=8")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((4, 3, 8, 12), (solved.GetProperty("times").GetInt32(), solved.GetProperty("top").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("count").GetInt32()));
        Assert.Equal(("4 · 3/8", "12/8", "3/2"), (solved.GetProperty("product").GetString(), solved.GetProperty("x").GetString(), solved.GetProperty("lowest").GetString()));
    }

    [Theory]
    [InlineData("fraction-times?a=3&b=2&c=3")]
    [InlineData("fraction-times?a=2&b=2&c=5")]
    [InlineData("fraction-times?a=7&b=2&c=5")]
    [InlineData("fraction-times?a=3&b=2&c=11")]
    [InlineData("fraction-times?a=3&b=2&c=5&d=1")]
    [InlineData("fraction-times?a=3&b=2")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
