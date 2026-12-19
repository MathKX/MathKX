using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A price cut by a percent over the service (specs/039): questions, answers, steps, and visuals.</summary>
public sealed class DiscountContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.discount.discount-small"; // seed 213 cuts 120 kr by 10 %
    private const string Medium = "numbers.discount.discount-medium"; // seed 46 cuts 350 kr by 40 %
    private const string Large = "numbers.discount.discount-large"; // seed 1307 cuts 750 kr by 20 %; seed 445 900 kr by 30 %

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "213", "discount(120, 10)", 120, 10, 108)]
    [InlineData(Medium, "46", "discount(350, 40)", 350, 40, 210)]
    [InlineData(Large, "1307", "discount(750, 20)", 750, 20, 600)]
    [InlineData(Large, "445", "discount(900, 30)", 900, 30, 630)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("discount", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("630", "correct", "discount.correct")]
    [InlineData("270", "incorrect", "discount.cut")]
    [InlineData("1170", "incorrect", "discount.raised")]
    [InlineData("870", "incorrect", "discount.minus")]
    [InlineData("629", "incorrect", "discount.generic")]
    [InlineData("630 kr", "correct", "discount.correct")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "445" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_the_cut_and_names_the_new_price_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/445/steps/help/0");
        Assert.Equal(("discount-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((900, 30), (visual.GetProperty("price").GetInt32(), visual.GetProperty("percent").GetInt32()));
        var cut = await Get($"/api/instances/{Large}/1/445/steps/help/1");
        Assert.Equal(270, cut.GetProperty("visual").GetProperty("cut").GetInt32());
        Assert.False(cut.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/445/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(630, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("discount?a=400&b=25", 3, 300)]
    [InlineData("discount?a=80&b=50", 2, 40)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int count, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(count, steps.GetArrayLength());
        Assert.Equal(x, steps[count - 1].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("discount?a=400&b=15")]
    [InlineData("discount?a=125&b=20")]
    [InlineData("discount?a=400")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
