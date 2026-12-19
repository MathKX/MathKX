using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The area of a triangle over the service (specs/036): questions, answers, steps, and visuals.</summary>
public sealed class TriangleAreaContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.triangle-area.triangle-small"; // seed 3 asks a base of 4 and a height of 3
    private const string Medium = "geometry.triangle-area.triangle-medium"; // seed 1 asks 8 and 5
    private const string Large = "geometry.triangle-area.triangle-large"; // seed 1 asks 10 and 7, seed 14 12 and 9

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "3", "triangle(4, 3)", 4, 3, 6)]
    [InlineData(Medium, "1", "triangle(8, 5)", 8, 5, 20)]
    [InlineData(Large, "1", "triangle(10, 7)", 10, 7, 35)]
    [InlineData(Large, "14", "triangle(12, 9)", 12, 9, 54)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("triangle-area", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("54", "correct", "triangle.correct")]
    [InlineData("108", "incorrect", "triangle.whole")]
    [InlineData("21", "incorrect", "triangle.sum")]
    [InlineData("53", "incorrect", "triangle.generic")]
    [InlineData("54 cm²", "correct", "triangle.correct")]
    [InlineData("54 cm³", "invalid-response", "invalid.notAnInteger")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "14" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_draws_the_rectangle_halves_it_and_names_the_area_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/14/steps/help/0");
        Assert.Equal(("triangle-half", 4, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal((12, 9, 4), (opening.GetProperty("visual").GetProperty("base").GetInt32(), opening.GetProperty("visual").GetProperty("height").GetInt32(), opening.GetProperty("visual").GetProperty("apex").GetInt32()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var rectangle = await Get($"/api/instances/{Large}/1/14/steps/help/1");
        Assert.Equal(108, rectangle.GetProperty("visual").GetProperty("rectangle").GetInt32());
        var halves = await Get($"/api/instances/{Large}/1/14/steps/help/2");
        Assert.Equal("halves", halves.GetProperty("visual").GetProperty("mark").GetString());
        Assert.False(halves.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/14/steps/help/3");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(54, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("triangle-area?a=6&b=4", 12)]
    [InlineData("triangle-area?a=5&b=6", 15)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(4, steps.GetArrayLength());
        Assert.Equal(x, steps[3].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("triangle-area?a=3&b=3")]
    [InlineData("triangle-area?a=13&b=2")]
    [InlineData("triangle-area?a=6")]
    [InlineData("triangle-area?a=6&b=4&c=2")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
