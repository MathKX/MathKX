using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Sharing in a ratio over the service (specs/038): questions, answers, steps, and visuals.</summary>
public sealed class RatioShareContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.ratio.ratio-small"; // seed 92 shares 24 kr as 1 : 2
    private const string Medium = "numbers.ratio.ratio-medium"; // seed 1321 shares 56 kr as 3 : 4
    private const string Large = "numbers.ratio.ratio-large"; // seed 552 shares 240 kr as 5 : 3; seed 583 450 kr as 2 : 7

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "92", "ratio(1, 2, 24)", 1, 2, 24, 8)]
    [InlineData(Medium, "1321", "ratio(3, 4, 56)", 3, 4, 56, 24)]
    [InlineData(Large, "552", "ratio(5, 3, 240)", 5, 3, 240, 150)]
    [InlineData(Large, "583", "ratio(2, 7, 450)", 2, 7, 450, 100)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("ratio-share", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("100", "correct", "ratio.correct")]
    [InlineData("350", "incorrect", "ratio.other")]
    [InlineData("50", "incorrect", "ratio.part")]
    [InlineData("225", "incorrect", "ratio.half")]
    [InlineData("99", "incorrect", "ratio.generic")]
    [InlineData("100 kr", "correct", "ratio.correct")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "583" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_one_part_and_names_the_share_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/583/steps/help/0");
        Assert.Equal(("ratio-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((2, 7, 450), (visual.GetProperty("first").GetInt32(), visual.GetProperty("second").GetInt32(), visual.GetProperty("whole").GetInt32()));
        var part = await Get($"/api/instances/{Large}/1/583/steps/help/1");
        Assert.Equal(50, part.GetProperty("visual").GetProperty("part").GetInt32());
        Assert.False(part.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/583/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(100, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("ratio-share?a=2&b=3&c=30", 12)]
    [InlineData("ratio-share?a=3&b=1&c=20", 15)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("ratio-share?a=2&b=4&c=30")]
    [InlineData("ratio-share?a=2&b=3&c=31")]
    [InlineData("ratio-share?a=2&b=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
