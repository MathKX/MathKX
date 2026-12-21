using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The range over the service (specs/054): questions, answers, steps, and visuals.</summary>
public sealed class DataRangeContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "statistics.range.range-small"; // seed 13: 5, 2, 4, and 9
    private const string Medium = "statistics.range.range-medium"; // seed 3: 50, 25, 20, and 35
    private const string Large = "statistics.range.range-large"; // seed 4: 2, 0, 8, and -4; seed 2: -6, -8, 2, and 6

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "13", "range(5, 2, 4, 9)", 5, 2, 4, 9, 7)]
    [InlineData(Medium, "3", "range(50, 25, 20, 35)", 50, 25, 20, 35, 30)]
    [InlineData(Large, "4", "range(2, 0, 8, -4)", 2, 0, 8, -4, 12)]
    [InlineData(Large, "2", "range(-6, -8, 2, 6)", -6, -8, 2, 6, 14)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int d, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("range", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("12", "correct", "range.correct")]
    [InlineData("8", "incorrect", "range.largest")]
    [InlineData("4", "incorrect", "range.sign")]
    [InlineData("−4", "incorrect", "range.sign")]
    [InlineData("-6", "incorrect", "range.ends")]
    [InlineData("5", "incorrect", "range.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "4" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_marks_the_smallest_and_the_largest_and_names_the_range_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/4/steps/help/0");
        Assert.Equal(("range-line", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((2, 0, 8, -4), (visual.GetProperty("a").GetInt32(), visual.GetProperty("b").GetInt32(), visual.GetProperty("c").GetInt32(), visual.GetProperty("d").GetInt32()));
        Assert.False(visual.TryGetProperty("low", out _));
        var steps = await Get($"/api/instances/{Large}/1/4/steps/help/1");
        Assert.Equal((-4, 8), (steps.GetProperty("visual").GetProperty("low").GetInt32(), steps.GetProperty("visual").GetProperty("high").GetInt32()));
        Assert.Equal("explain.range.ends", steps.GetProperty("text").GetProperty("code").GetString());
        Assert.False(steps.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/4/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(12, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("range?a=3&b=8&c=5&d=10", 7)]
    [InlineData("range?a=-4&b=2&c=6&d=-2", 10)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("range?a=7&b=2&c=9&d=4")]
    [InlineData("range?a=3&b=3&c=5&d=10")]
    [InlineData("range?a=3&b=8")]
    [InlineData("range?a=3&b=8&c=5")]
    [InlineData("range?a=3&b=8&c=5&d=101")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
