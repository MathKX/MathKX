using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A decimal taken from a decimal over the service (specs/062): questions, answers, steps, and visuals.</summary>
public sealed class DecimalDifferenceContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.subtracting-decimals.decimal-difference-small"; // seed 1 asks 1.1 − 0.7
    private const string Medium = "numbers.subtracting-decimals.decimal-difference-medium"; // seed 6 asks 1.5 − 0.73
    private const string Large = "numbers.subtracting-decimals.decimal-difference-large"; // seed 1 asks 4.34 − 1.6

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "1.1 − 0.7", 110, 70)]
    [InlineData(Medium, "6", "1.5 − 0.73", 150, 73)]
    [InlineData(Large, "1", "4.34 − 1.6", 434, 160)]
    public async Task An_instance_carries_hundredths_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("decimal-difference", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", a - b, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("0,77", "correct", "decdiff.correct")]
    [InlineData("0.770", "correct", "decdiff.correct")]
    [InlineData("2,23", "incorrect", "decdiff.added")]
    [InlineData("1,23", "incorrect", "decdiff.turned")]
    [InlineData("0,58", "incorrect", "decdiff.lined")]
    [InlineData("0,87", "incorrect", "decdiff.exchange")]
    [InlineData("7,7", "incorrect", "decdiff.point")]
    [InlineData("3", "incorrect", "decdiff.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "6" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_fills_the_empty_place_and_names_the_difference_last()
    {
        static string Row(JsonElement digits) => string.Join(' ', digits.EnumerateArray().Select(d => d.ValueKind == JsonValueKind.Null ? "-" : $"{d.GetInt32()}"));
        var opening = await Get($"/api/instances/{Medium}/1/6/steps/help/0");
        Assert.Equal(("decimal-columns", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(("1 5 -", "0 7 3"), (Row(opening.GetProperty("visual").GetProperty("first")), Row(opening.GetProperty("visual").GetProperty("second"))));
        var filled = (await Get($"/api/instances/{Medium}/1/6/steps/help/1")).GetProperty("visual");
        Assert.Equal("1 5 0", Row(filled.GetProperty("first")));
        Assert.False(filled.TryGetProperty("x", out _) || filled.TryGetProperty("difference", out _) || filled.TryGetProperty("exchanged", out _));
        var closing = await Get($"/api/instances/{Medium}/1/6/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal(("0 14 10", "0 7 7", "0.77"), (Row(solved.GetProperty("exchanged")), Row(solved.GetProperty("difference")), solved.GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/decimal-difference?a=150&b=50")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal(("1.0", "1"), (solved.GetProperty("x").GetString(), solved.GetProperty("shorter").GetString()));
        Assert.False(solved.TryGetProperty("exchanged", out _)); // nothing was
    }

    [Theory]
    [InlineData("decimal-difference?a=50&b=25")]
    [InlineData("decimal-difference?a=23&b=50")]
    [InlineData("decimal-difference?a=200&b=25")]
    [InlineData("decimal-difference?a=50&b=23&c=1")]
    [InlineData("decimal-difference?a=50")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
