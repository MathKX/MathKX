using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A term of a sequence over the service (specs/058): questions, answers, steps, and visuals.</summary>
public sealed class NumberSequenceContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "functions.number-sequences.sequence-small"; // seed 4: number 7 of 5, 8, 11
    private const string Medium = "functions.number-sequences.sequence-medium"; // seed 8: number 14 of 7, 15, 23
    private const string Large = "functions.number-sequences.sequence-large"; // seed 6: number 9 of 97, 93, 89; seed 10: number 8 of 89, 84, 79

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "4", "sequence(5, 8, 11, 7)", 5, 8, 11, 7, 23)]
    [InlineData(Medium, "8", "sequence(7, 15, 23, 14)", 7, 15, 23, 14, 111)]
    [InlineData(Large, "6", "sequence(97, 93, 89, 9)", 97, 93, 89, 9, 65)]
    [InlineData(Large, "10", "sequence(89, 84, 79, 8)", 89, 84, 79, 8, 54)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int d, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("sequence", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("23", "correct", "sequence.correct")]
    [InlineData("26", "incorrect", "sequence.extra")]
    [InlineData("18", "incorrect", "sequence.start")]
    [InlineData("21", "incorrect", "sequence.times")]
    [InlineData("14", "incorrect", "sequence.next")]
    [InlineData("24", "incorrect", "sequence.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Small, version = 1, seed = "4" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_counts_the_steps_and_names_the_term_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/6/steps/help/0");
        Assert.Equal(("sequence-steps", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(-4, opening.GetProperty("visual").GetProperty("change").GetInt32());
        Assert.False(opening.GetProperty("visual").TryGetProperty("steps", out _));
        var counted = (await Get($"/api/instances/{Large}/1/6/steps/help/1")).GetProperty("visual");
        Assert.Equal(8, counted.GetProperty("steps").GetInt32());
        Assert.False(counted.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/6/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal((32, 65), (closing.GetProperty("visual").GetProperty("moved").GetInt32(), closing.GetProperty("visual").GetProperty("x").GetInt32()));
    }

    [Theory]
    [InlineData("sequence?a=4&b=7&c=10&d=8", 25)]
    [InlineData("sequence?a=70&b=66&c=62&d=9", 38)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("sequence?a=4&b=7&c=11&d=8")]
    [InlineData("sequence?a=3&b=6&c=9&d=8")]
    [InlineData("sequence?a=4&b=7&c=10")]
    public async Task Sequences_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
