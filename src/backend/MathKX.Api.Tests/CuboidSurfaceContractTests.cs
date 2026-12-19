using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The surface area of a box over the service (specs/035): questions, answers, steps, and visuals.</summary>
public sealed class CuboidSurfaceContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.cuboid-surface-area.surface-small"; // seed 5 asks 2 by 1 by 3
    private const string Medium = "geometry.cuboid-surface-area.surface-medium"; // seed 107 asks 4 by 5 by 2
    private const string Large = "geometry.cuboid-surface-area.surface-large"; // seed 38 asks 6 by 4 by 5, seed 690 8 by 2 by 7

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "5", "surface(2, 1, 3)", 2, 1, 3, 22)]
    [InlineData(Medium, "107", "surface(4, 5, 2)", 4, 5, 2, 76)]
    [InlineData(Large, "38", "surface(6, 4, 5)", 6, 4, 5, 148)]
    [InlineData(Large, "690", "surface(8, 2, 7)", 8, 2, 7, 172)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("cuboid-surface", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("172", "correct", "surface.correct")]
    [InlineData("86", "incorrect", "surface.half")] // 16 + 56 + 14
    [InlineData("112", "incorrect", "surface.volume")] // and 2 · 56 too
    [InlineData("56", "incorrect", "surface.face")]
    [InlineData("32", "incorrect", "surface.pair")] // 2 · 16
    [InlineData("28", "incorrect", "surface.pair")] // 2 · 14
    [InlineData("171", "incorrect", "surface.generic")]
    [InlineData("172 cm²", "correct", "surface.correct")]
    [InlineData("172 cm³", "invalid-response", "invalid.notAnInteger")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "690" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_takes_each_pair_of_faces_and_names_the_surface_area_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/690/steps/help/0");
        Assert.Equal(("cuboid-faces", 5, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(8, opening.GetProperty("visual").GetProperty("length").GetInt32());
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var top = await Get($"/api/instances/{Large}/1/690/steps/help/1");
        Assert.Equal(("top", 16), (top.GetProperty("visual").GetProperty("face").GetString(), top.GetProperty("visual").GetProperty("top").GetInt32()));
        var front = await Get($"/api/instances/{Large}/1/690/steps/help/2");
        Assert.Equal(("front", 56), (front.GetProperty("visual").GetProperty("face").GetString(), front.GetProperty("visual").GetProperty("front").GetInt32()));
        var side = await Get($"/api/instances/{Large}/1/690/steps/help/3");
        Assert.Equal(("side", 14), (side.GetProperty("visual").GetProperty("face").GetString(), side.GetProperty("visual").GetProperty("side").GetInt32()));
        Assert.False(side.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/690/steps/help/4");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(172, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("cuboid-surface?a=3&b=2&c=2", 32)]
    [InlineData("cuboid-surface?a=5&b=2&c=3", 62)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(5, steps.GetArrayLength());
        Assert.Equal(x, steps[4].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("cuboid-surface?a=1&b=1&c=1")]
    [InlineData("cuboid-surface?a=11&b=2&c=2")]
    [InlineData("cuboid-surface?a=3&b=2")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
