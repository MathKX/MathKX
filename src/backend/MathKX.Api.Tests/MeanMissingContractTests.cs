using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The missing number from the mean over the service (specs/043): questions, answers, steps, and visuals.</summary>
public sealed class MeanMissingContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "statistics.mean-missing.mean-missing-small"; // seed 228: mean 4, 2 and 3
    private const string Medium = "statistics.mean-missing.mean-missing-medium"; // seed 717: mean 12, 8 and 13
    private const string Large = "statistics.mean-missing.mean-missing-large"; // seed 1081: mean 40, 20 and 35; seed 4084: mean 60, 45 and 50

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "228", "mean(2, 3, ?) = 4", 4, 2, 3, 7)]
    [InlineData(Medium, "717", "mean(8, 13, ?) = 12", 12, 8, 13, 15)]
    [InlineData(Large, "1081", "mean(20, 35, ?) = 40", 40, 20, 35, 65)]
    [InlineData(Large, "4084", "mean(45, 50, ?) = 60", 60, 45, 50, 85)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("mean-missing", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("15", "correct", "missing.correct")]
    [InlineData("36", "incorrect", "missing.total")]
    [InlineData("21", "incorrect", "missing.known")]
    [InlineData("12", "incorrect", "missing.mean")]
    [InlineData("8", "incorrect", "missing.given")]
    [InlineData("16", "incorrect", "missing.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "717" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_the_total_and_names_the_third_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/717/steps/help/0");
        Assert.Equal(("mean-missing-bars", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal(12, visual.GetProperty("mean").GetInt32());
        Assert.Equal([8, 13], visual.GetProperty("values").EnumerateArray().Select(v => v.GetInt32()));
        var total = await Get($"/api/instances/{Medium}/1/717/steps/help/1");
        Assert.Equal((36, 21), (total.GetProperty("visual").GetProperty("together").GetInt32(), total.GetProperty("visual").GetProperty("known").GetInt32()));
        Assert.False(total.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Medium}/1/717/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(15, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/mean-missing?a=6&b=3&c=5")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(10, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("mean-missing?a=6&b=4&c=5")]
    [InlineData("mean-missing?a=6&b=3")]
    [InlineData("mean-missing?a=6&b=3&c=5&d=1")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
