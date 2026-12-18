using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Units of mass over the service (specs/031): questions, answers, steps, and visuals.</summary>
public sealed class MassUnitContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Smaller = "geometry.mass-units.mass-to-smaller"; // seed 30 asks 4 hg in g
    private const string Larger = "geometry.mass-units.mass-to-larger"; // seed 52 asks 6000 g in kg
    private const string Both = "geometry.mass-units.mass-both-ways"; // seed 261 asks 5 t in kg, seed 664 70 hg in kg

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Smaller, "30", "mass(4, 100, 1)", 4, 100, 1, 400)]
    [InlineData(Larger, "52", "mass(6000, 1, 1000)", 6000, 1, 1000, 6)]
    [InlineData(Both, "261", "mass(5, 1000000, 1000)", 5, 1000000, 1000, 5000)]
    [InlineData(Both, "664", "mass(70, 100, 1000)", 70, 100, 1000, 7)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("mass-unit", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Both, "664", "7", "correct", "mass.correct")]
    [InlineData(Both, "664", "70", "incorrect", "mass.same")]
    [InlineData(Both, "664", "700", "incorrect", "mass.wrongWay")]
    [InlineData(Both, "664", "5", "incorrect", "mass.generic")]
    [InlineData(Both, "664", "x", "invalid-response", "invalid.notAnInteger")]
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
        var opening = await Get($"/api/instances/{Larger}/1/52/steps/help/0");
        Assert.Equal(("mass-ladder", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(4, opening.GetProperty("visual").GetProperty("units").GetArrayLength());
        Assert.Equal(("g", "kg"), (opening.GetProperty("text").GetProperty("values").GetProperty("from").GetString(), opening.GetProperty("text").GetProperty("values").GetProperty("to").GetString()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Larger}/1/52/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(6, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("mass-unit?a=3&b=1000&c=100", 10, 30)]
    [InlineData("mass-unit?a=500&b=1&c=100", 100, 5)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int factor, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(factor, steps[1].GetProperty("visual").GetProperty("factor").GetInt32());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("mass-unit?a=455&b=100&c=1000")] // not a whole number of kilograms
    [InlineData("mass-unit?a=3&b=1000&c=10")] // no unit of 10 grams
    [InlineData("mass-unit?a=3&b=1000")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
