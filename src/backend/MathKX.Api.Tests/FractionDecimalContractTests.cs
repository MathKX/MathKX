using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A fraction as a decimal over the service (specs/065): questions, answers, steps, and visuals.</summary>
public sealed class FractionDecimalContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.fractions-as-decimals.fraction-decimal-small"; // seed 46 asks 3/5
    private const string Medium = "numbers.fractions-as-decimals.fraction-decimal-medium"; // seed 13 asks 1/4
    private const string Large = "numbers.fractions-as-decimals.fraction-decimal-large"; // seed 36 asks 9/5

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "46", "3/5 = ?", 3, 5, 60)]
    [InlineData(Medium, "13", "1/4 = ?", 1, 4, 25)]
    [InlineData(Large, "36", "9/5 = ?", 9, 5, 180)]
    public async Task An_instance_carries_the_fraction_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int answerInHundredths)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("fraction-decimal", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", answerInHundredths, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("1,8", "correct", "fdec.correct")]
    [InlineData("1.80", "correct", "fdec.correct")]
    [InlineData("9,5", "incorrect", "fdec.digits")]
    [InlineData("1,4", "incorrect", "fdec.rest")]
    [InlineData("0,2", "incorrect", "fdec.part")]
    [InlineData("18", "incorrect", "fdec.point")]
    [InlineData("4", "incorrect", "fdec.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "36" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_square_and_names_the_decimal_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/13/steps/help/0");
        Assert.Equal(("decimal-square", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Medium}/1/13/steps/help/1")).GetProperty("visual");
        Assert.Equal(100, cut.GetProperty("cells").GetInt32());
        Assert.False(cut.TryGetProperty("x", out _) || cut.TryGetProperty("count", out _));
        var closing = await Get($"/api/instances/{Medium}/1/13/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal((25, "0.25"), (solved.GetProperty("count").GetInt32(), solved.GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/fraction-decimal?a=2&b=4")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((1, 4, 2, 100, 50), (solved.GetProperty("squares").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("coloured").GetInt32(), solved.GetProperty("cells").GetInt32(), solved.GetProperty("count").GetInt32()));
        Assert.Equal(("0.50", "0.5"), (solved.GetProperty("x").GetString(), solved.GetProperty("shorter").GetString()));
    }

    [Theory]
    [InlineData("fraction-decimal?a=1&b=3")]
    [InlineData("fraction-decimal?a=8&b=4")]
    [InlineData("fraction-decimal?a=13&b=4")]
    [InlineData("fraction-decimal?a=1&b=0")]
    [InlineData("fraction-decimal?a=3&b=4&c=1")]
    [InlineData("fraction-decimal?a=3")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
