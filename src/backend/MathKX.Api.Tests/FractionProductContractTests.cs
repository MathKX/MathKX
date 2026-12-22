using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A fraction times a fraction over the service (specs/059): questions, answers, steps, and visuals.</summary>
public sealed class FractionProductContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.multiplying-fractions.fraction-product-small"; // seed 1 asks 1/4 · 1/6
    private const string Medium = "numbers.multiplying-fractions.fraction-product-medium"; // seed 8 asks 1/8 · 4/5
    private const string Large = "numbers.multiplying-fractions.fraction-product-large"; // seed 2 asks 3/7 · 4/5, seed 11 asks 4/5 · 3/4

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "1/4 · 1/6", 1, 4, 1, 6)]
    [InlineData(Medium, "8", "1/8 · 4/5", 1, 8, 4, 5)]
    [InlineData(Large, "2", "3/7 · 4/5", 3, 7, 4, 5)]
    [InlineData(Large, "11", "4/5 · 3/4", 4, 5, 3, 4)]
    public async Task An_instance_carries_both_fractions_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int d)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("fraction-product", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", a * c, b * d), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("12/20", "correct", "fprod.correct")]
    [InlineData("3/5", "correct", "fprod.correct")]
    [InlineData("12", "incorrect", "fprod.count")]
    [InlineData("12/9", "incorrect", "fprod.denominators")]
    [InlineData("7/9", "incorrect", "fprod.parts")]
    [InlineData("31/20", "incorrect", "fprod.sum")]
    [InlineData("16/15", "incorrect", "fprod.crossed")]
    [InlineData("11/20", "incorrect", "fprod.generic")]
    [InlineData("12/0", "invalid-response", "invalid.zeroDenominator")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "11" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_rectangle_and_names_the_product_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/11/steps/help/0");
        Assert.Equal(("product-grid", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("rows", out _));
        var cut = (await Get($"/api/instances/{Large}/1/11/steps/help/1")).GetProperty("visual");
        Assert.Equal((4, 20), (cut.GetProperty("rows").GetInt32(), cut.GetProperty("all").GetInt32()));
        Assert.False(cut.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/11/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(("12/20", "3/5"), (closing.GetProperty("visual").GetProperty("x").GetString(), closing.GetProperty("visual").GetProperty("lowest").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/fraction-product?a=2&b=3&c=4&d=5")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal("8/15", steps[2].GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("fraction-product?a=1&b=2&c=1&d=2")]
    [InlineData("fraction-product?a=2&b=4&c=1&d=3")]
    [InlineData("fraction-product?a=2&b=3&c=4")]
    public async Task Fractions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
