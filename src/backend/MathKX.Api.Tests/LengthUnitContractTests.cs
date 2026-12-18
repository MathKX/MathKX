using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Units of length over the service (specs/028): questions, answers, steps, and visuals.</summary>
public sealed class LengthUnitContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Smaller = "geometry.length-units.length-to-smaller"; // seed 55 asks 6 dm in cm
    private const string Larger = "geometry.length-units.length-to-larger"; // seed 53 asks 800 cm in m
    private const string Both = "geometry.length-units.length-both-ways"; // seed 603 asks 7 km in m, seed 430 12 m in mm

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Smaller, "55", "length(6, 100, 10)", 6, 100, 10, 60)]
    [InlineData(Larger, "53", "length(800, 10, 1000)", 800, 10, 1000, 8)]
    [InlineData(Both, "603", "length(7, 1000000, 1000)", 7, 1000000, 1000, 7000)]
    [InlineData(Both, "430", "length(12, 1000, 1)", 12, 1000, 1, 12000)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("length-unit", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Larger, "53", "8", "correct", "length.correct")]
    [InlineData(Larger, "53", "800", "incorrect", "length.same")]
    [InlineData(Larger, "53", "80000", "incorrect", "length.wrongWay")]
    [InlineData(Larger, "53", "80", "incorrect", "length.factor")]
    [InlineData(Larger, "53", "5", "incorrect", "length.generic")]
    [InlineData(Larger, "53", "x", "invalid-response", "invalid.notAnInteger")]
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
    public async Task The_help_climbs_the_ladder_and_names_the_answer_last()
    {
        var opening = await Get($"/api/instances/{Larger}/1/53/steps/help/0");
        Assert.Equal(("unit-ladder", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(5, opening.GetProperty("visual").GetProperty("units").GetArrayLength());
        Assert.Equal(("cm", "m"), (opening.GetProperty("text").GetProperty("values").GetProperty("from").GetString(), opening.GetProperty("text").GetProperty("values").GetProperty("to").GetString()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Larger}/1/53/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(8, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("length-unit?a=3&b=1000&c=10", 100, 300)]
    [InlineData("length-unit?a=4000&b=1&c=1000", 1000, 4)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int factor, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(factor, steps[1].GetProperty("visual").GetProperty("factor").GetInt32());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("length-unit?a=450&b=10&c=1000")] // not a whole number of metres
    [InlineData("length-unit?a=3&b=1000000&c=10")] // 100 000 apart
    [InlineData("length-unit?a=3&b=1000&c=5")]
    [InlineData("length-unit?a=3&b=1000")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
