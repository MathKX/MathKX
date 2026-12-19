using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A price raised by a percent over the service (specs/044): questions, answers, steps, and visuals.</summary>
public sealed class MarkupContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.markup.markup-small"; // seed 2 raises 120 kr by 10 %
    private const string Medium = "numbers.markup.markup-medium"; // seed 208 raises 240 kr by 25 %
    private const string Large = "numbers.markup.markup-large"; // seed 1831 raises 800 kr by 30 %; seed 442 650 kr by 40 %

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "2", "markup(120, 10)", 120, 10, 132)]
    [InlineData(Medium, "208", "markup(240, 25)", 240, 25, 300)]
    [InlineData(Large, "1831", "markup(800, 30)", 800, 30, 1040)]
    [InlineData(Large, "442", "markup(650, 40)", 650, 40, 910)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("markup", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("910", "correct", "markup.correct")]
    [InlineData("260", "incorrect", "markup.rise")]
    [InlineData("390", "incorrect", "markup.lowered")]
    [InlineData("690", "incorrect", "markup.plus")]
    [InlineData("911", "incorrect", "markup.generic")]
    [InlineData("910 kr", "correct", "markup.correct")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "442" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_the_rise_and_names_the_new_price_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/442/steps/help/0");
        Assert.Equal(("markup-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((650, 40), (visual.GetProperty("price").GetInt32(), visual.GetProperty("percent").GetInt32()));
        var rise = await Get($"/api/instances/{Large}/1/442/steps/help/1");
        Assert.Equal(260, rise.GetProperty("visual").GetProperty("rise").GetInt32());
        Assert.False(rise.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/442/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(910, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("markup?a=400&b=25", 500)]
    [InlineData("markup?a=60&b=100", 120)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("markup?a=400&b=15")]
    [InlineData("markup?a=50&b=100")]
    [InlineData("markup?a=400")]
    [InlineData("markup?a=400&b=25&c=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
