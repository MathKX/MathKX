using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The area of a parallelogram over the service (specs/049): questions, answers, steps, and visuals.</summary>
public sealed class ParallelogramAreaContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.parallelogram-area.parallelogram-small"; // seed 10 asks a base of 5 and a height of 3
    private const string Medium = "geometry.parallelogram-area.parallelogram-medium"; // seed 78 asks 9 and 6
    private const string Large = "geometry.parallelogram-area.parallelogram-large"; // seed 8 asks 11 and 8, seed 37 12 and 5

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "10", "parallelogram(5, 3)", 5, 3, 15)]
    [InlineData(Medium, "78", "parallelogram(9, 6)", 9, 6, 54)]
    [InlineData(Large, "8", "parallelogram(11, 8)", 11, 8, 88)]
    [InlineData(Large, "37", "parallelogram(12, 5)", 12, 5, 60)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("parallelogram-area", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("60", "correct", "para.correct")]
    [InlineData("30", "incorrect", "para.half")]
    [InlineData("17", "incorrect", "para.sum")]
    [InlineData("59", "incorrect", "para.generic")]
    [InlineData("60 cm²", "correct", "para.correct")]
    [InlineData("60 cm³", "invalid-response", "invalid.notAnInteger")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "37" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_triangle_moves_it_and_names_the_area_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/37/steps/help/0");
        Assert.Equal(("parallelogram-move", 4, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal((12, 5, 4), (opening.GetProperty("visual").GetProperty("base").GetInt32(), opening.GetProperty("visual").GetProperty("height").GetInt32(), opening.GetProperty("visual").GetProperty("shift").GetInt32()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var cut = await Get($"/api/instances/{Large}/1/37/steps/help/1");
        Assert.Equal("cut", cut.GetProperty("visual").GetProperty("mark").GetString());
        var moved = await Get($"/api/instances/{Large}/1/37/steps/help/2");
        Assert.Equal("moved", moved.GetProperty("visual").GetProperty("mark").GetString());
        Assert.False(moved.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/37/steps/help/3");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(60, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("parallelogram-area?a=6&b=4", 24)]
    [InlineData("parallelogram-area?a=7&b=3", 21)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(4, steps.GetArrayLength());
        Assert.Equal(x, steps[3].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("parallelogram-area?a=1&b=3")]
    [InlineData("parallelogram-area?a=13&b=2")]
    [InlineData("parallelogram-area?a=6&b=11")]
    [InlineData("parallelogram-area?a=6")]
    [InlineData("parallelogram-area?a=6&b=4&c=2")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
