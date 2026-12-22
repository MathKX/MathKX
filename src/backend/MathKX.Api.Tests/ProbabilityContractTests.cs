using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The probability of one draw over the service (specs/057): questions, answers, steps, and visuals.</summary>
public sealed class ProbabilityContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "statistics.probability.probability-small"; // seed 5: 3 red and 5 blue; seed 2: 4 and 2
    private const string Medium = "statistics.probability.probability-medium"; // seed 4: 9 and 3
    private const string Large = "statistics.probability.probability-large"; // seed 4: 5 and 15; seed 12: 5 and 13

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "5", "probability(3, 5)", 3, 5, 8)]
    [InlineData(Medium, "4", "probability(9, 3)", 9, 3, 12)]
    [InlineData(Large, "4", "probability(5, 15)", 5, 15, 20)]
    [InlineData(Large, "12", "probability(5, 13)", 5, 13, 18)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int total)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("probability", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", a, total), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("4/6", "correct", "chance.correct")]
    [InlineData("2/3", "correct", "chance.correct")]
    [InlineData("4", "incorrect", "chance.count")]
    [InlineData("4/2", "incorrect", "chance.toOther")]
    [InlineData("2/6", "incorrect", "chance.other")]
    [InlineData("6/4", "incorrect", "chance.flipped")]
    [InlineData("1/6", "incorrect", "chance.one")]
    [InlineData("5/6", "incorrect", "chance.generic")]
    [InlineData("x", "invalid-response", "invalid.notAFraction")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Small, version = 1, seed = "2" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_counts_the_balls_and_names_the_probability_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/4/steps/help/0");
        Assert.Equal(("probability-balls", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal((9, 3), (opening.GetProperty("visual").GetProperty("red").GetInt32(), opening.GetProperty("visual").GetProperty("blue").GetInt32()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("all", out _));
        var counted = (await Get($"/api/instances/{Medium}/1/4/steps/help/1")).GetProperty("visual");
        Assert.Equal(12, counted.GetProperty("all").GetInt32());
        Assert.False(counted.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Medium}/1/4/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(("9/12", "3/4"), (closing.GetProperty("visual").GetProperty("x").GetString(), closing.GetProperty("visual").GetProperty("lowest").GetString()));
    }

    [Theory]
    [InlineData("probability?a=3&b=4", "3/7")]
    [InlineData("probability?a=6&b=4", "6/10")]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, string x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("probability?a=1&b=3")]
    [InlineData("probability?a=11&b=10")]
    [InlineData("probability?a=3")]
    [InlineData("probability?a=3&b=4&c=2")]
    public async Task Bags_the_working_cannot_draw_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
