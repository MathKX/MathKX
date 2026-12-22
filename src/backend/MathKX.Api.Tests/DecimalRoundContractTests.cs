using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Rounding a decimal over the service (specs/069): questions, answers, steps, and visuals.</summary>
public sealed class DecimalRoundContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.rounding-decimals.decimal-round-small"; // seed 4 asks 86.5 to a whole number
    private const string Medium = "numbers.rounding-decimals.decimal-round-medium"; // seed 6 asks 6.96 to a tenth
    private const string Large = "numbers.rounding-decimals.decimal-round-large"; // seed 2 asks 6.45 to a whole number

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "4", "round(86.5, 1)", 8650, 100, 8700)]
    [InlineData(Medium, "6", "round(6.96, 0.1)", 696, 10, 700)]
    [InlineData(Large, "2", "round(6.45, 1)", 645, 100, 600)]
    public async Task An_instance_carries_hundredths_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int answerInHundredths)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("decimal-round", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", answerInHundredths, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("6", "correct", "decround.correct")]
    [InlineData("6,0", "correct", "decround.correct")]
    [InlineData("7", "incorrect", "decround.chained")]
    [InlineData("6,45", "incorrect", "decround.unchanged")]
    [InlineData("6.5", "incorrect", "decround.place")]
    [InlineData("60", "incorrect", "decround.point")]
    [InlineData("5", "incorrect", "decround.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "2" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_draws_the_line_and_names_the_answer_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/6/steps/help/0");
        Assert.Equal(("rounding-line-decimal", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(["lower", "upper"], opening.GetProperty("visual").EnumerateObject().Select(p => p.Name));
        var halfway = (await Get($"/api/instances/{Medium}/1/6/steps/help/1")).GetProperty("visual");
        Assert.Equal("6.95", halfway.GetProperty("half").GetString());
        Assert.False(halfway.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Medium}/1/6/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal("7.0", closing.GetProperty("visual").GetProperty("x").GetString());
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/decimal-round?a=470&b=100")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(["4", "5", "4.5", "5"], steps[2].GetProperty("visual").EnumerateObject().Select(p => p.Value.GetString()));
    }

    [Theory]
    [InlineData("decimal-round?a=340&b=10")]
    [InlineData("decimal-round?a=1247&b=10")]
    [InlineData("decimal-round?a=347&b=50")]
    [InlineData("decimal-round?a=73&b=100")]
    [InlineData("decimal-round?a=347&b=0")]
    [InlineData("decimal-round?a=347&b=10&c=1")]
    [InlineData("decimal-round?a=347")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
