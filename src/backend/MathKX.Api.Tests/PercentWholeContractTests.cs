using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The whole from a part and its percent over the service (specs/046): questions, answers, steps, and visuals.</summary>
public sealed class PercentWholeContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.whole-from-percent.whole-from-percent-small"; // seed 51: 20 % are 6
    private const string Medium = "numbers.whole-from-percent.whole-from-percent-medium"; // seed 72: 35 % are 21
    private const string Large = "numbers.whole-from-percent.whole-from-percent-large"; // seed 899: 75 % are 90; seed 556: 60 % are 66

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "51", "percent-whole(6, 20)", 6, 20, 30)]
    [InlineData(Medium, "72", "percent-whole(21, 35)", 21, 35, 60)]
    [InlineData(Large, "899", "percent-whole(90, 75)", 90, 75, 120)]
    [InlineData(Large, "556", "percent-whole(66, 60)", 66, 60, 110)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("percent-whole", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("60", "correct", "whole.correct")]
    [InlineData("60 elever", "correct", "whole.correct")]
    [InlineData("21", "incorrect", "whole.given")]
    [InlineData("3", "incorrect", "whole.one")]
    [InlineData("39", "incorrect", "whole.rest")]
    [InlineData("61", "incorrect", "whole.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "72" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_one_part_and_names_all_the_pupils_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/899/steps/help/0");
        Assert.Equal(("percent-whole-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((90, 75), (visual.GetProperty("part").GetInt32(), visual.GetProperty("percent").GetInt32()));
        var cut = (await Get($"/api/instances/{Large}/1/899/steps/help/1")).GetProperty("visual");
        Assert.Equal((3, 4, 30), (cut.GetProperty("top").GetInt32(), cut.GetProperty("bottom").GetInt32(), cut.GetProperty("each").GetInt32()));
        Assert.False(cut.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/899/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(120, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("percent-whole?a=12&b=30", 40)]
    [InlineData("percent-whole?a=7&b=25", 28)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("percent-whole?a=5&b=30")]
    [InlineData("percent-whole?a=25&b=25")]
    [InlineData("percent-whole?a=12")]
    [InlineData("percent-whole?a=12&b=30&c=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
