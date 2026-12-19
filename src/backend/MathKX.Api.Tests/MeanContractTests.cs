using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The mean over the service (specs/033): questions, answers, steps, and visuals.</summary>
public sealed class MeanContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "statistics.mean.mean-small"; // seed 119 asks 2, 9, and 4
    private const string Twenty = "statistics.mean.mean-twenty"; // seed 5630 asks 3, 18, and 12
    private const string Large = "statistics.mean.mean-large"; // seed 5661 asks 15, 90, and 45, seed 377 30, 55, and 95

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "119", "mean(2, 9, 4)", 2, 9, 4, 5)]
    [InlineData(Twenty, "5630", "mean(3, 18, 12)", 3, 18, 12, 11)]
    [InlineData(Large, "5661", "mean(15, 90, 45)", 15, 90, 45, 50)]
    [InlineData(Large, "377", "mean(30, 55, 95)", 30, 55, 95, 60)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("mean", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Large, "377", "60", "correct", "mean.correct")]
    [InlineData(Large, "377", "180", "incorrect", "mean.sum")]
    [InlineData(Large, "377", "90", "incorrect", "mean.half")]
    [InlineData(Large, "377", "55", "incorrect", "mean.middle")]
    [InlineData(Large, "377", "65", "incorrect", "mean.range")]
    [InlineData(Large, "377", "61", "incorrect", "mean.generic")]
    [InlineData(Large, "377", "x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_adds_the_numbers_and_names_the_mean_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/377/steps/help/0");
        Assert.Equal(("mean-bars", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(3, opening.GetProperty("visual").GetProperty("values").GetArrayLength());
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var sum = await Get($"/api/instances/{Large}/1/377/steps/help/1");
        Assert.Equal(180, sum.GetProperty("visual").GetProperty("sum").GetInt32());
        var closing = await Get($"/api/instances/{Large}/1/377/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(60, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("mean?a=4&b=8&c=6", 6)]
    [InlineData("mean?a=2&b=3&c=10", 5)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("mean?a=4&b=8&c=7")] // a mean of 19/3
    [InlineData("mean?a=5&b=5&c=5")] // all the same
    [InlineData("mean?a=0&b=3&c=6")]
    [InlineData("mean?a=4&b=8")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
