using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A decimal as a fraction over the service (specs/066): questions, answers, steps, and visuals.</summary>
public sealed class DecimalFractionContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.decimals-as-fractions.decimal-fraction-small"; // seed 2 asks 0.5
    private const string Medium = "numbers.decimals-as-fractions.decimal-fraction-medium"; // seed 8 asks 0.25
    private const string Large = "numbers.decimals-as-fractions.decimal-fraction-large"; // seed 30 asks 1.3

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "2", "0.5 = ?", 5, 10)]
    [InlineData(Medium, "8", "0.25 = ?", 25, 100)]
    [InlineData(Large, "30", "1.3 = ?", 13, 10)]
    public async Task An_instance_carries_the_decimal_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("decimal-fraction", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", a, b), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("13/10", "correct", "dfrac.correct")]
    [InlineData("26/20", "correct", "dfrac.correct")]
    [InlineData("13", "incorrect", "dfrac.count")]
    [InlineData("1/3", "incorrect", "dfrac.digits")]
    [InlineData("3/10", "incorrect", "dfrac.whole")]
    [InlineData("10/13", "incorrect", "dfrac.flipped")]
    [InlineData("13/100", "incorrect", "dfrac.place")]
    [InlineData("1/2", "incorrect", "dfrac.generic")]
    [InlineData("1,3", "invalid-response", "invalid.notAFraction")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "30" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_square_and_names_the_fraction_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/8/steps/help/0");
        Assert.Equal(("place-square", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Medium}/1/8/steps/help/1")).GetProperty("visual");
        Assert.Equal(100, cut.GetProperty("cells").GetInt32());
        Assert.False(cut.TryGetProperty("x", out _) || cut.TryGetProperty("lowest", out _));
        var closing = await Get($"/api/instances/{Medium}/1/8/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal(("0.25", "25/100", "1/4"), (solved.GetProperty("decimal").GetString(), solved.GetProperty("x").GetString(), solved.GetProperty("lowest").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/decimal-fraction?a=16&b=10")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((2, 10, 16, 10), (solved.GetProperty("squares").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("coloured").GetInt32(), solved.GetProperty("cells").GetInt32()));
        Assert.Equal(("1.6", "16/10", "8/5"), (solved.GetProperty("decimal").GetString(), solved.GetProperty("x").GetString(), solved.GetProperty("lowest").GetString()));
    }

    [Theory]
    [InlineData("decimal-fraction?a=3&b=4")]
    [InlineData("decimal-fraction?a=40&b=100")]
    [InlineData("decimal-fraction?a=31&b=10")]
    [InlineData("decimal-fraction?a=1&b=0")]
    [InlineData("decimal-fraction?a=3&b=10&c=1")]
    [InlineData("decimal-fraction?a=3")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
