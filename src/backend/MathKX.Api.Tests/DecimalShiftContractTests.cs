using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A decimal times 10 or 100 over the service (specs/067): questions, answers, steps, and visuals.</summary>
public sealed class DecimalShiftContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.decimals-times-ten.decimal-shift-small"; // seed 5 asks 0.9 · 10
    private const string Medium = "numbers.decimals-times-ten.decimal-shift-medium"; // seed 8 asks 0.25 · 10
    private const string Large = "numbers.decimals-times-ten.decimal-shift-large"; // seed 1 asks 4.06 · 100

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "5", "0.9 · 10", 90, 1000, 900)]
    [InlineData(Medium, "8", "0.25 · 10", 25, 1000, 250)]
    [InlineData(Large, "1", "4.06 · 100", 406, 10000, 40600)]
    public async Task An_instance_carries_hundredths_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int answerInHundredths)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("decimal-shift", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", answerInHundredths, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("406", "correct", "decshift.correct")]
    [InlineData("406.0", "correct", "decshift.correct")]
    [InlineData("4,0600", "incorrect", "decshift.unchanged")]
    [InlineData("0,0406", "incorrect", "decshift.smaller")]
    [InlineData("40,6", "incorrect", "decshift.places")]
    [InlineData("400,06", "incorrect", "decshift.parts")]
    [InlineData("104,06", "incorrect", "decshift.added")]
    [InlineData("407", "incorrect", "decshift.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "1" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_moves_the_digits_and_names_the_product_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/8/steps/help/0");
        Assert.Equal(("place-shift", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(["top", "first"], opening.GetProperty("visual").EnumerateObject().Select(p => p.Name));
        var moved = (await Get($"/api/instances/{Medium}/1/8/steps/help/1")).GetProperty("visual");
        Assert.Equal(1, moved.GetProperty("moves").GetInt32());
        Assert.False(moved.TryGetProperty("x", out _) || moved.TryGetProperty("second", out _));
        var closing = await Get($"/api/instances/{Medium}/1/8/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(("[2,5,null]", "2.5"), (closing.GetProperty("visual").GetProperty("second").GetRawText(), closing.GetProperty("visual").GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/decimal-shift?a=460&b=10000")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((2, 2, "460"), (solved.GetProperty("top").GetInt32(), solved.GetProperty("moves").GetInt32(), solved.GetProperty("x").GetString()));
        Assert.Equal(("[null,null,4,6]", "[4,6,0,null]"), (solved.GetProperty("first").GetRawText(), solved.GetProperty("second").GetRawText()));
    }

    [Theory]
    [InlineData("decimal-shift?a=300&b=1000")]
    [InlineData("decimal-shift?a=350&b=300")]
    [InlineData("decimal-shift?a=1001&b=1000")]
    [InlineData("decimal-shift?a=350&b=0")]
    [InlineData("decimal-shift?a=350&b=1000&c=1")]
    [InlineData("decimal-shift?a=350")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
