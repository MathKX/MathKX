using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A side from the area over the service (specs/041): questions, answers, steps, and visuals.</summary>
public sealed class AreaSideContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.area-side.area-side-small"; // seed 1: 15 cm², a side of 3 cm
    private const string Medium = "geometry.area-side.area-side-medium"; // seed 242: 56 cm², 8 cm
    private const string Large = "geometry.area-side.area-side-large"; // seed 61: 72 cm², 9 cm; seed 29: 132 cm², 11 cm

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "width(15, 3)", 15, 3, 5)]
    [InlineData(Medium, "242", "width(56, 8)", 56, 8, 7)]
    [InlineData(Large, "61", "width(72, 9)", 72, 9, 8)]
    [InlineData(Large, "29", "width(132, 11)", 132, 11, 12)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("area-side", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("8", "correct", "width.correct")]
    [InlineData("8 cm", "correct", "width.correct")]
    [InlineData("63", "incorrect", "width.minus")]
    [InlineData("27", "incorrect", "width.perimeter")]
    [InlineData("648", "incorrect", "width.times")]
    [InlineData("9", "incorrect", "width.given")]
    [InlineData("7", "incorrect", "width.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "61" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_lays_one_row_and_names_the_other_side_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/61/steps/help/0");
        Assert.Equal(("area-side-grid", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((72, 9), (visual.GetProperty("area").GetInt32(), visual.GetProperty("side").GetInt32()));
        var row = await Get($"/api/instances/{Large}/1/61/steps/help/1");
        Assert.Equal(9, row.GetProperty("visual").GetProperty("row").GetInt32());
        Assert.False(row.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/61/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(8, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/area-side?a=24&b=6")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(4, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("area-side?a=36&b=6")]
    [InlineData("area-side?a=25&b=6")]
    [InlineData("area-side?a=24")]
    [InlineData("area-side?a=24&b=6&c=3")]
    [InlineData("area-side?a=24&b=6&d=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
