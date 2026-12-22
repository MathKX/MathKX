using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A decimal times a whole number or a decimal over the service (specs/063): questions, answers, steps, and visuals.</summary>
public sealed class DecimalProductContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.multiplying-decimals.decimal-product-small"; // seed 7 asks 1.8 · 3
    private const string Medium = "numbers.multiplying-decimals.decimal-product-medium"; // seed 5 asks 0.5 · 0.4
    private const string Large = "numbers.multiplying-decimals.decimal-product-large"; // seed 3 asks 1.3 · 1.7

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "7", "1.8 · 3", 180, 300, 540)]
    [InlineData(Medium, "5", "0.5 · 0.4", 50, 40, 20)]
    [InlineData(Large, "3", "1.3 · 1.7", 130, 170, 221)]
    public async Task An_instance_carries_hundredths_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int answerInHundredths)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("decimal-product", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", answerInHundredths, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("2,21", "correct", "decprod.correct")]
    [InlineData("2.210", "correct", "decprod.correct")]
    [InlineData("22,1", "incorrect", "decprod.tenths")]
    [InlineData("3", "incorrect", "decprod.added")]
    [InlineData("1,21", "incorrect", "decprod.parts")]
    [InlineData("221", "incorrect", "decprod.point")]
    [InlineData("4", "incorrect", "decprod.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "3" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_rectangle_and_names_the_product_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/5/steps/help/0");
        Assert.Equal(("decimal-area", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Empty(opening.GetProperty("visual").EnumerateObject());
        var cut = (await Get($"/api/instances/{Medium}/1/5/steps/help/1")).GetProperty("visual");
        Assert.Equal((5, 4), (cut.GetProperty("rows").GetInt32(), cut.GetProperty("columns").GetInt32()));
        Assert.False(cut.TryGetProperty("x", out _) || cut.TryGetProperty("count", out _));
        var closing = await Get($"/api/instances/{Medium}/1/5/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal((20, "0.20", "0.2"), (solved.GetProperty("count").GetInt32(), solved.GetProperty("x").GetString(), solved.GetProperty("shorter").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/decimal-product?a=40&b=300")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((4, 3, 12, "1.2"), (solved.GetProperty("rows").GetInt32(), solved.GetProperty("columns").GetInt32(), solved.GetProperty("count").GetInt32(), solved.GetProperty("x").GetString()));
        Assert.False(solved.TryGetProperty("shorter", out _));
    }

    [Theory]
    [InlineData("decimal-product?a=150&b=300")]
    [InlineData("decimal-product?a=300&b=40")]
    [InlineData("decimal-product?a=25&b=40")]
    [InlineData("decimal-product?a=30&b=510")]
    [InlineData("decimal-product?a=30&b=40&c=1")]
    [InlineData("decimal-product?a=30")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
