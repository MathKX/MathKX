using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The percentage a price is cut by over the service (specs/047): questions, answers, steps, and visuals.</summary>
public sealed class CutPercentContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.cut-percent.cut-percent-small"; // seed 72: 200 kr to 140 kr
    private const string Medium = "numbers.cut-percent.cut-percent-medium"; // seed 83: 160 kr to 40 kr
    private const string Large = "numbers.cut-percent.cut-percent-large"; // seed 78: 250 kr to 150 kr; seed 448: 800 kr to 520 kr

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "72", "cut-percent(200, 140)", 200, 140, 30)]
    [InlineData(Medium, "83", "cut-percent(160, 40)", 160, 40, 75)]
    [InlineData(Large, "78", "cut-percent(250, 150)", 250, 150, 40)]
    [InlineData(Large, "448", "cut-percent(800, 520)", 800, 520, 35)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("cut-percent", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("75", "correct", "drop.correct")]
    [InlineData("75 %", "correct", "drop.correct")]
    [InlineData("120", "incorrect", "drop.amount")]
    [InlineData("25", "incorrect", "drop.left")]
    [InlineData("300", "incorrect", "drop.newBase")]
    [InlineData("76", "incorrect", "drop.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "83" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_the_cut_and_names_the_percent_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/448/steps/help/0");
        Assert.Equal(("cut-percent-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((800, 520), (visual.GetProperty("price").GetInt32(), visual.GetProperty("now").GetInt32()));
        var cut = (await Get($"/api/instances/{Large}/1/448/steps/help/1")).GetProperty("visual");
        Assert.Equal((280, 7, 20), (cut.GetProperty("cut").GetInt32(), cut.GetProperty("top").GetInt32(), cut.GetProperty("bottom").GetInt32()));
        Assert.False(cut.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/448/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal((5, 35), (closing.GetProperty("visual").GetProperty("each").GetInt32(), closing.GetProperty("visual").GetProperty("x").GetInt32()));
    }

    [Theory]
    [InlineData("cut-percent?a=400&b=300", 25)]
    [InlineData("cut-percent?a=50&b=20", 60)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("cut-percent?a=300&b=200")]
    [InlineData("cut-percent?a=100&b=90")]
    [InlineData("cut-percent?a=400")]
    [InlineData("cut-percent?a=400&b=300&c=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
