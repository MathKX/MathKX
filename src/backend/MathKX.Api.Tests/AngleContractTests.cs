using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Angles over the service (specs/032): questions, answers, steps, and visuals.</summary>
public sealed class AngleContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Line = "geometry.angles.angle-line"; // seed 32 asks 35° on a line
    private const string Triangle = "geometry.angles.angle-triangle"; // seed 79 asks 75° and 40° in a triangle
    private const string All = "geometry.angles.angle-all"; // seed 2753 asks 140° and 95° around a point, seed 1370 40° and 105° in a triangle

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Line, "32", "angle(35, 0, 0)", 35, 0, 0, 145)]
    [InlineData(Triangle, "79", "angle(75, 40, 1)", 75, 40, 1, 65)]
    [InlineData(All, "2753", "angle(140, 95, 2)", 140, 95, 2, 125)]
    [InlineData(All, "1370", "angle(40, 105, 1)", 40, 105, 1, 35)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("missing-angle", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Triangle, "79", "65", "correct", "angle.correct")]
    [InlineData(Triangle, "79", "245", "incorrect", "angle.total")]
    [InlineData(Triangle, "79", "105", "incorrect", "angle.one")]
    [InlineData(Triangle, "79", "115", "incorrect", "angle.added")]
    [InlineData(Triangle, "79", "75", "incorrect", "angle.same")]
    [InlineData(Triangle, "79", "60", "incorrect", "angle.generic")]
    [InlineData(Triangle, "79", "x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_adds_the_angles_and_names_the_answer_last()
    {
        var opening = await Get($"/api/instances/{Triangle}/1/79/steps/help/0");
        Assert.Equal(("angle-figure", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(2, opening.GetProperty("visual").GetProperty("angles").GetArrayLength());
        Assert.Equal(180, opening.GetProperty("visual").GetProperty("full").GetInt32());
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Triangle}/1/79/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(65, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("missing-angle?a=130&b=0&c=0", 2, 50)]
    [InlineData("missing-angle?a=60&b=70&c=1", 3, 50)]
    [InlineData("missing-angle?a=150&b=120&c=2", 3, 90)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int count, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(count, steps.GetArrayLength());
        Assert.Equal(x, steps[count - 1].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("missing-angle?a=100&b=75&c=1")] // the third angle would be 5°
    [InlineData("missing-angle?a=130&b=20&c=0")] // a line gives one angle
    [InlineData("missing-angle?a=60&b=70&c=3")] // no such figure
    [InlineData("missing-angle?a=60&b=70")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
