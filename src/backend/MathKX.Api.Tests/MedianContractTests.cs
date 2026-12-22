using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The median over the service (specs/056): questions, answers, steps, and visuals.</summary>
public sealed class MedianContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "statistics.median.median-small"; // seed 1: 4, 8, 2, and 9
    private const string Medium = "statistics.median.median-medium"; // seed 3: 15, 10, 25, and 40
    private const string Large = "statistics.median.median-large"; // seed 3: 8, -8, -6, and 2; seed 1: 4, -2, -8, and 6

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "median(4, 8, 2, 9)", 4, 8, 2, 9, 6)]
    [InlineData(Medium, "3", "median(15, 10, 25, 40)", 15, 10, 25, 40, 20)]
    [InlineData(Large, "3", "median(8, -8, -6, 2)", 8, -8, -6, 2, -2)]
    [InlineData(Large, "1", "median(4, -2, -8, 6)", 4, -2, -8, 6, 1)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int d, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("median", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("-2", "correct", "median.correct")]
    [InlineData("−2", "correct", "median.correct")]
    [InlineData("-6", "incorrect", "median.middle")]
    [InlineData("−4", "incorrect", "median.sum")]
    [InlineData("-7", "incorrect", "median.unsorted")]
    [InlineData("-1", "incorrect", "median.mean")]
    [InlineData("3", "incorrect", "median.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "3" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_marks_the_two_in_the_middle_and_names_the_median_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/3/steps/help/0");
        Assert.Equal(("median-line", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((8, -8, -6, 2), (visual.GetProperty("a").GetInt32(), visual.GetProperty("b").GetInt32(), visual.GetProperty("c").GetInt32(), visual.GetProperty("d").GetInt32()));
        Assert.False(visual.TryGetProperty("low", out _));
        var steps = await Get($"/api/instances/{Large}/1/3/steps/help/1");
        Assert.Equal((-6, 2), (steps.GetProperty("visual").GetProperty("low").GetInt32(), steps.GetProperty("visual").GetProperty("high").GetInt32()));
        Assert.Equal("explain.median.middle", steps.GetProperty("text").GetProperty("code").GetString());
        Assert.False(steps.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/3/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(-2, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("median?a=9&b=2&c=5&d=10", 7)]
    [InlineData("median?a=-4&b=2&c=-6&d=6", -1)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("median?a=1&b=2&c=5&d=10")]
    [InlineData("median?a=3&b=3&c=5&d=10")]
    [InlineData("median?a=9&b=2")]
    [InlineData("median?a=9&b=2&c=5")]
    [InlineData("median?a=9&b=2&c=5&d=101")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
