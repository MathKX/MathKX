using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The slope of a line through two points over the service (specs/053): questions, answers, steps, and visuals.</summary>
public sealed class SlopeContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "functions.slope.slope-small"; // seed 45: (5, 1) and (7, 7)
    private const string Medium = "functions.slope.slope-medium"; // seed 53: (1, 0) and (3, 10)
    private const string Large = "functions.slope.slope-large"; // seed 508: (3, 10) and (7, 2); seed 82: (0, 9) and (3, 0)

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "45", "slope(5, 1, 7, 7)", 5, 1, 7, 7, 3)]
    [InlineData(Medium, "53", "slope(1, 0, 3, 10)", 1, 0, 3, 10, 5)]
    [InlineData(Large, "508", "slope(3, 10, 7, 2)", 3, 10, 7, 2, -2)]
    [InlineData(Large, "82", "slope(0, 9, 3, 0)", 0, 9, 3, 0, -3)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int d, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("slope", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("-2", "correct", "slope.correct")]
    [InlineData("−2", "correct", "slope.correct")]
    [InlineData("-8", "incorrect", "slope.rise")]
    [InlineData("4", "incorrect", "slope.run")]
    [InlineData("2", "incorrect", "slope.sign")]
    [InlineData("5", "incorrect", "slope.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "508" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_steps_from_one_point_to_the_other_and_names_the_slope_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/508/steps/help/0");
        Assert.Equal(("slope-grid", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((3, 10, 7, 2), (visual.GetProperty("a").GetInt32(), visual.GetProperty("b").GetInt32(), visual.GetProperty("c").GetInt32(), visual.GetProperty("d").GetInt32()));
        Assert.False(visual.TryGetProperty("run", out _));
        var steps = await Get($"/api/instances/{Large}/1/508/steps/help/1");
        Assert.Equal((4, -8), (steps.GetProperty("visual").GetProperty("run").GetInt32(), steps.GetProperty("visual").GetProperty("rise").GetInt32()));
        Assert.Equal("explain.slope.down", steps.GetProperty("text").GetProperty("code").GetString());
        Assert.False(steps.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/508/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(-2, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("slope?a=1&b=3&c=4&d=9", 2)]
    [InlineData("slope?a=2&b=9&c=5&d=3", -2)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("slope?a=1&b=3&c=4&d=8")]
    [InlineData("slope?a=1&b=3&c=2&d=5")]
    [InlineData("slope?a=1&b=3")]
    [InlineData("slope?a=1&b=3&c=4")]
    [InlineData("slope?a=1&b=3&c=4&d=12")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
