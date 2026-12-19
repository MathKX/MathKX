using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The height of a box from its volume over the service (specs/042): questions, answers, steps, and visuals.</summary>
public sealed class BoxHeightContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.box-height.box-height-small"; // seed 29: 36 cm³, 3 by 3
    private const string Medium = "geometry.box-height.box-height-medium"; // seed 43: 120 cm³, 6 by 4
    private const string Large = "geometry.box-height.box-height-large"; // seed 141: 504 cm³, 9 by 7; seed 11: 180 cm³, 10 by 6

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "29", "height(36, 3, 3)", 36, 3, 3, 4)]
    [InlineData(Medium, "43", "height(120, 6, 4)", 120, 6, 4, 5)]
    [InlineData(Large, "141", "height(504, 9, 7)", 504, 9, 7, 8)]
    [InlineData(Large, "11", "height(180, 10, 6)", 180, 10, 6, 3)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("box-height", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("5", "correct", "height.correct")]
    [InlineData("5 cm", "correct", "height.correct")]
    [InlineData("24", "incorrect", "height.base")]
    [InlineData("20", "incorrect", "height.oneSide")]
    [InlineData("96", "incorrect", "height.minus")]
    [InlineData("6", "incorrect", "height.given")]
    [InlineData("7", "incorrect", "height.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "43" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_counts_one_layer_and_names_the_height_last()
    {
        var opening = await Get($"/api/instances/{Medium}/1/43/steps/help/0");
        Assert.Equal(("box-height-layers", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((120, 6, 4), (visual.GetProperty("volume").GetInt32(), visual.GetProperty("length").GetInt32(), visual.GetProperty("width").GetInt32()));
        var layer = await Get($"/api/instances/{Medium}/1/43/steps/help/1");
        Assert.Equal(24, layer.GetProperty("visual").GetProperty("base").GetInt32());
        Assert.False(layer.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Medium}/1/43/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(5, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/box-height?a=60&b=5&c=3")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(4, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("box-height?a=45&b=5&c=3")]
    [InlineData("box-height?a=60&b=5")]
    [InlineData("box-height?a=60&b=5&c=3&d=1")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
