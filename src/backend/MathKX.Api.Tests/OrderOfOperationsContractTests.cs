using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The order of operations over the service (specs/024): questions, answers, steps, and visuals.</summary>
public sealed class OrderOfOperationsContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Plus = "numbers.order-of-operations.plus-times"; // seed 1630 asks 5 + 3 · 4
    private const string Brackets = "numbers.order-of-operations.brackets-times"; // seed 3625 asks (2 + 6) · 3
    private const string Minus = "numbers.order-of-operations.minus-times"; // seed 1849 asks 40 − 6 · 5

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Plus, "1630", "plus-times", "5 + 3 · 4", 5, 3, 4, 17)]
    [InlineData(Brackets, "3625", "brackets-times", "(2 + 6) · 3", 2, 6, 3, 24)]
    [InlineData(Minus, "1849", "minus-times", "40 − 6 · 5", 40, 6, 5, 10)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string form, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal((form, prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Plus, "1630", "17", "correct", "addtimes.correct")]
    [InlineData(Plus, "1630", "32", "incorrect", "addtimes.leftToRight")]
    [InlineData(Plus, "1630", "12", "incorrect", "addtimes.generic")]
    [InlineData(Brackets, "3625", "20", "incorrect", "brackets.ignored")]
    [InlineData(Minus, "1849", "170", "incorrect", "subtimes.leftToRight")]
    [InlineData(Minus, "1849", "x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData(Plus, "1630", 12)]
    [InlineData(Brackets, "3625", 8)]
    [InlineData(Minus, "1849", 30)]
    public async Task The_help_works_the_first_part_first_and_names_the_answer_last(string definition, string seed, int first)
    {
        var opening = await Get($"/api/instances/{definition}/1/{seed}/steps/help/0");
        Assert.Equal(("order-steps", 2, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(first, opening.GetProperty("visual").GetProperty("first").GetInt32());
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{definition}/1/{seed}/steps/help/1");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.True(closing.GetProperty("visual").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData("plus-times?a=3&b=4&c=2", 8, 11)]
    [InlineData("minus-times?a=20&b=4&c=3", 12, 8)]
    [InlineData("brackets-times?a=3&b=4&c=2", 7, 14)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int first, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(2, steps.GetArrayLength());
        Assert.Equal(first, steps[0].GetProperty("visual").GetProperty("first").GetInt32());
        Assert.Equal(x, steps[1].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("minus-times?a=7&b=4&c=2")] // below 0
    [InlineData("plus-times?a=3&b=4&c=1")] // c from 2
    [InlineData("plus-times?a=3&b=4")]
    [InlineData("brackets-times?a=101&b=4&c=2")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
