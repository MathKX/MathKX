using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Finding the percent over the service (specs/045): questions, answers, steps, and visuals.</summary>
public sealed class FindPercentContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.find-the-percent.find-percent-small"; // seed 26: 9 of 12
    private const string Medium = "numbers.find-the-percent.find-percent-medium"; // seed 655: 14 of 40; seed 110: 15 of 60
    private const string Large = "numbers.find-the-percent.find-percent-large"; // seed 647: 72 of 180; seed 634: 110 of 200

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "26", "find-percent(9, 12)", 9, 12, 75)]
    [InlineData(Medium, "655", "find-percent(14, 40)", 14, 40, 35)]
    [InlineData(Large, "647", "find-percent(72, 180)", 72, 180, 40)]
    [InlineData(Large, "634", "find-percent(110, 200)", 110, 200, 55)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("find-percent", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("25", "correct", "portion.correct")]
    [InlineData("25 %", "correct", "portion.correct")]
    [InlineData("15", "incorrect", "portion.count")]
    [InlineData("75", "incorrect", "portion.other")]
    [InlineData("4", "incorrect", "portion.flipped")]
    [InlineData("26", "incorrect", "portion.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "110" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_strip_and_names_the_percent_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/647/steps/help/0");
        Assert.Equal(("find-percent-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((72, 180), (visual.GetProperty("part").GetInt32(), visual.GetProperty("whole").GetInt32()));
        var cut = await Get($"/api/instances/{Large}/1/647/steps/help/1");
        Assert.Equal((2, 5), (cut.GetProperty("visual").GetProperty("top").GetInt32(), cut.GetProperty("visual").GetProperty("bottom").GetInt32()));
        Assert.False(cut.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/647/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal((20, 40), (closing.GetProperty("visual").GetProperty("each").GetInt32(), closing.GetProperty("visual").GetProperty("x").GetInt32()));
    }

    [Theory]
    [InlineData("find-percent?a=15&b=60", 25)]
    [InlineData("find-percent?a=3&b=10", 30)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("find-percent?a=1&b=3")]
    [InlineData("find-percent?a=25&b=100")]
    [InlineData("find-percent?a=15")]
    [InlineData("find-percent?a=15&b=60&c=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
