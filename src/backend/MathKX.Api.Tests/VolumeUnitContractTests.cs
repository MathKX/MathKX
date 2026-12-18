using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Units of volume over the service (specs/030): questions, answers, steps, and visuals.</summary>
public sealed class VolumeUnitContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Smaller = "geometry.volume-units.volume-to-smaller"; // seed 25 asks 4 dl in ml
    private const string Larger = "geometry.volume-units.volume-to-larger"; // seed 17 asks 30 cl in dl
    private const string Both = "geometry.volume-units.volume-both-ways"; // seed 1257 asks 6 l in cl, seed 1651 5000 ml in l

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Smaller, "25", "volume(4, 100, 1)", 4, 100, 1, 400)]
    [InlineData(Larger, "17", "volume(30, 10, 100)", 30, 10, 100, 3)]
    [InlineData(Both, "1257", "volume(6, 1000, 10)", 6, 1000, 10, 600)]
    [InlineData(Both, "1651", "volume(5000, 1, 1000)", 5000, 1, 1000, 5)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("volume-unit", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Both, "1651", "5", "correct", "volume.correct")]
    [InlineData(Both, "1651", "5000", "incorrect", "volume.same")]
    [InlineData(Both, "1651", "5000000", "incorrect", "volume.wrongWay")]
    [InlineData(Both, "1651", "50", "incorrect", "volume.factor")]
    [InlineData(Both, "1651", "7", "incorrect", "volume.generic")]
    [InlineData(Both, "1651", "x", "invalid-response", "invalid.notAnInteger")]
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
        var opening = await Get($"/api/instances/{Larger}/1/17/steps/help/0");
        Assert.Equal(("volume-ladder", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(4, opening.GetProperty("visual").GetProperty("units").GetArrayLength());
        Assert.Equal(("cl", "dl"), (opening.GetProperty("text").GetProperty("values").GetProperty("from").GetString(), opening.GetProperty("text").GetProperty("values").GetProperty("to").GetString()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Larger}/1/17/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(3, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("volume-unit?a=2&b=1000&c=100", 10, 20)]
    [InlineData("volume-unit?a=300&b=1&c=100", 100, 3)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int factor, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(factor, steps[1].GetProperty("visual").GetProperty("factor").GetInt32());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("volume-unit?a=450&b=10&c=1000")] // not a whole number of litres
    [InlineData("volume-unit?a=3&b=1000000&c=1000")] // no such unit of volume
    [InlineData("volume-unit?a=3&b=1000")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
