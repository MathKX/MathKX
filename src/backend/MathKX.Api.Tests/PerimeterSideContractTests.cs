using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A side from the perimeter over the service (specs/040): questions, answers, steps, and visuals.</summary>
public sealed class PerimeterSideContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.perimeter-side.perimeter-side-small"; // seed 24: 18 cm, a side of 4 cm
    private const string Medium = "geometry.perimeter-side.perimeter-side-medium"; // seed 7: 34 cm, 7 cm
    private const string Large = "geometry.perimeter-side.perimeter-side-large"; // seed 543: 70 cm, 12 cm; seed 1470: 82 cm, 25 cm

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "24", "side(18, 4)", 18, 4, 5)]
    [InlineData(Medium, "7", "side(34, 7)", 34, 7, 10)]
    [InlineData(Large, "543", "side(70, 12)", 70, 12, 23)]
    [InlineData(Large, "1470", "side(82, 25)", 82, 25, 16)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("perimeter-side", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("23", "correct", "side.correct")]
    [InlineData("23 cm", "correct", "side.correct")]
    [InlineData("58", "incorrect", "side.oneSide")]
    [InlineData("46", "incorrect", "side.notHalved")]
    [InlineData("35", "incorrect", "side.half")]
    [InlineData("12", "incorrect", "side.given")]
    [InlineData("22", "incorrect", "side.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "543" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_halves_the_perimeter_and_names_the_other_side_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/543/steps/help/0");
        Assert.Equal(("perimeter-side-figure", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((70, 12), (visual.GetProperty("perimeter").GetInt32(), visual.GetProperty("side").GetInt32()));
        var half = await Get($"/api/instances/{Large}/1/543/steps/help/1");
        Assert.Equal(35, half.GetProperty("visual").GetProperty("half").GetInt32());
        Assert.False(half.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/543/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(23, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/perimeter-side?a=30&b=6")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(9, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("perimeter-side?a=24&b=6")]
    [InlineData("perimeter-side?a=31&b=6")]
    [InlineData("perimeter-side?a=30")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
