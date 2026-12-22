using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A decimal divided by a whole number or a decimal over the service (specs/064): questions, answers, steps, and visuals.</summary>
public sealed class DecimalQuotientContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.dividing-decimals.decimal-quotient-small"; // seed 1 asks 3.6 : 4
    private const string Medium = "numbers.dividing-decimals.decimal-quotient-medium"; // seed 2 asks 2.4 : 0.8
    private const string Large = "numbers.dividing-decimals.decimal-quotient-large"; // seed 4 asks 7.7 : 1.1

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "3.6 : 4", 360, 400, 90)]
    [InlineData(Medium, "2", "2.4 : 0.8", 240, 80, 300)]
    [InlineData(Large, "4", "7.7 : 1.1", 770, 110, 700)]
    public async Task An_instance_carries_hundredths_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int answerInHundredths)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("decimal-quotient", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", answerInHundredths, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("7", "correct", "decquot.correct")]
    [InlineData("7.0", "correct", "decquot.correct")]
    [InlineData("0,7", "incorrect", "decquot.kept")]
    [InlineData("8,47", "incorrect", "decquot.multiplied")]
    [InlineData("6,6", "incorrect", "decquot.subtracted")]
    [InlineData("70", "incorrect", "decquot.point")]
    [InlineData("4", "incorrect", "decquot.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "4" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_bar_and_names_the_quotient_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/2/steps/help/0");
        Assert.Equal(("decimal-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(["tenths"], opening.GetProperty("visual").EnumerateObject().Select(p => p.Name));
        var cut = (await Get($"/api/instances/{Medium}/1/2/steps/help/1")).GetProperty("visual");
        Assert.Equal((24, 8), (cut.GetProperty("tenths").GetInt32(), cut.GetProperty("size").GetInt32()));
        Assert.False(cut.TryGetProperty("x", out _) || cut.TryGetProperty("parts", out _));
        var closing = await Get($"/api/instances/{Medium}/1/2/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal((3, "3"), (solved.GetProperty("parts").GetInt32(), solved.GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/decimal-quotient?a=240&b=400")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((24, 4, 6, "0.6"), (solved.GetProperty("tenths").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("size").GetInt32(), solved.GetProperty("x").GetString()));
    }

    [Theory]
    [InlineData("decimal-quotient?a=450&b=150")]
    [InlineData("decimal-quotient?a=600&b=300")]
    [InlineData("decimal-quotient?a=130&b=30")]
    [InlineData("decimal-quotient?a=120&b=0")]
    [InlineData("decimal-quotient?a=120&b=30&c=1")]
    [InlineData("decimal-quotient?a=120")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
