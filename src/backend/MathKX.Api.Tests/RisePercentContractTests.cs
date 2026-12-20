using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The percentage a price is raised by over the service (specs/048): questions, answers, steps, and visuals.</summary>
public sealed class RisePercentContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.rise-percent.rise-percent-small"; // seed 81: 80 kr to 140 kr; seed 17: 200 kr to 250 kr
    private const string Medium = "numbers.rise-percent.rise-percent-medium"; // seed 517: 300 kr to 390 kr
    private const string Large = "numbers.rise-percent.rise-percent-large"; // seed 40: 400 kr to 680 kr; seed 5: 500 kr to 900 kr

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "81", "rise-percent(80, 140)", 80, 140, 75)]
    [InlineData(Medium, "517", "rise-percent(300, 390)", 300, 390, 30)]
    [InlineData(Large, "40", "rise-percent(400, 680)", 400, 680, 70)]
    [InlineData(Large, "5", "rise-percent(500, 900)", 500, 900, 80)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("rise-percent", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("25", "correct", "rise.correct")]
    [InlineData("25 %", "correct", "rise.correct")]
    [InlineData("50", "incorrect", "rise.amount")]
    [InlineData("125", "incorrect", "rise.total")]
    [InlineData("20", "incorrect", "rise.newBase")]
    [InlineData("26", "incorrect", "rise.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Small, version = 1, seed = "17" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_the_rise_and_names_the_percent_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/40/steps/help/0");
        Assert.Equal(("rise-percent-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((400, 680), (visual.GetProperty("price").GetInt32(), visual.GetProperty("now").GetInt32()));
        var rise = (await Get($"/api/instances/{Large}/1/40/steps/help/1")).GetProperty("visual");
        Assert.Equal((280, 7, 10), (rise.GetProperty("rise").GetInt32(), rise.GetProperty("top").GetInt32(), rise.GetProperty("bottom").GetInt32()));
        Assert.False(rise.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/40/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal((10, 70), (closing.GetProperty("visual").GetProperty("each").GetInt32(), closing.GetProperty("visual").GetProperty("x").GetInt32()));
    }

    [Theory]
    [InlineData("rise-percent?a=400&b=500", 25)]
    [InlineData("rise-percent?a=50&b=80", 60)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("rise-percent?a=300&b=400")]
    [InlineData("rise-percent?a=100&b=110")]
    [InlineData("rise-percent?a=400")]
    [InlineData("rise-percent?a=400&b=500&c=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
