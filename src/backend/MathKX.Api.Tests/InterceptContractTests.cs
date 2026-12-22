using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Where a line through two points crosses the y axis, over the service (specs/055): questions, answers, steps, and visuals.</summary>
public sealed class InterceptContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "functions.intercept.intercept-small"; // seed 4: (1, 7) and (4, 10)
    private const string Medium = "functions.intercept.intercept-medium"; // seed 2: (1, 9) and (4, 6)
    private const string Large = "functions.intercept.intercept-large"; // seed 2: (2, 6) and (5, 0); seed 12: (1, 5) and (3, 1)

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "4", "intercept(1, 7, 4, 10)", 1, 7, 4, 10, 6)]
    [InlineData(Medium, "2", "intercept(1, 9, 4, 6)", 1, 9, 4, 6, 10)]
    [InlineData(Large, "2", "intercept(2, 6, 5, 0)", 2, 6, 5, 0, 10)]
    [InlineData(Large, "12", "intercept(1, 5, 3, 1)", 1, 5, 3, 1, 7)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int d, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("intercept", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("10", "correct", "intercept.correct")]
    [InlineData("6", "incorrect", "intercept.point")]
    [InlineData("0", "incorrect", "intercept.point")]
    [InlineData("-2", "incorrect", "intercept.slope")]
    [InlineData("−2", "incorrect", "intercept.slope")]
    [InlineData("2", "incorrect", "intercept.direction")]
    [InlineData("8", "incorrect", "intercept.onestep")]
    [InlineData("5", "incorrect", "intercept.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "2" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_steps_to_the_slope_and_names_the_intercept_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/2/steps/help/0");
        Assert.Equal(("intercept-grid", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((2, 6, 5, 0), (visual.GetProperty("a").GetInt32(), visual.GetProperty("b").GetInt32(), visual.GetProperty("c").GetInt32(), visual.GetProperty("d").GetInt32()));
        Assert.False(visual.TryGetProperty("run", out _));
        var steps = await Get($"/api/instances/{Large}/1/2/steps/help/1");
        Assert.Equal((3, -6, -2), (steps.GetProperty("visual").GetProperty("run").GetInt32(), steps.GetProperty("visual").GetProperty("rise").GetInt32(), steps.GetProperty("visual").GetProperty("m").GetInt32()));
        Assert.Equal("explain.intercept.down", steps.GetProperty("text").GetProperty("code").GetString());
        Assert.False(steps.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/2/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(10, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("intercept?a=2&b=6&c=5&d=9", 4)]
    [InlineData("intercept?a=1&b=7&c=3&d=3", 9)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("intercept?a=2&b=6&c=5&d=8")]
    [InlineData("intercept?a=0&b=3&c=2&d=5")]
    [InlineData("intercept?a=2&b=6")]
    [InlineData("intercept?a=2&b=6&c=5")]
    [InlineData("intercept?a=1&b=3&c=4&d=12")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
