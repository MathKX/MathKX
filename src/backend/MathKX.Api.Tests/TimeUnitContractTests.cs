using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Units of time over the service (specs/029): questions, answers, steps, and visuals.</summary>
public sealed class TimeUnitContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Smaller = "geometry.time-units.time-to-smaller"; // seed 22 asks 5 hours in minutes
    private const string Larger = "geometry.time-units.time-to-larger"; // seed 14 asks 240 seconds in minutes
    private const string Both = "geometry.time-units.time-both-ways"; // seed 514 asks 4 days in hours, seed 153 600 minutes in hours

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Smaller, "22", "time(5, 3600, 60)", 5, 3600, 60, 300)]
    [InlineData(Larger, "14", "time(240, 1, 60)", 240, 1, 60, 4)]
    [InlineData(Both, "514", "time(4, 86400, 3600)", 4, 86400, 3600, 96)]
    [InlineData(Both, "153", "time(600, 60, 3600)", 600, 60, 3600, 10)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("time-unit", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Both, "153", "10", "correct", "time.correct")]
    [InlineData(Both, "153", "600", "incorrect", "time.same")]
    [InlineData(Both, "153", "36000", "incorrect", "time.wrongWay")]
    [InlineData(Both, "153", "6", "incorrect", "time.decimal")]
    [InlineData(Both, "153", "7", "incorrect", "time.generic")]
    [InlineData(Both, "153", "x", "invalid-response", "invalid.notAnInteger")]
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
        var opening = await Get($"/api/instances/{Larger}/1/14/steps/help/0");
        Assert.Equal(("time-ladder", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(4, opening.GetProperty("visual").GetProperty("units").GetArrayLength());
        Assert.Equal(("s", "min"), (opening.GetProperty("text").GetProperty("values").GetProperty("from").GetString(), opening.GetProperty("text").GetProperty("values").GetProperty("to").GetString()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Larger}/1/14/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(4, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("time-unit?a=3&b=3600&c=60", 60, 180)]
    [InlineData("time-unit?a=48&b=3600&c=86400", 24, 2)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int factor, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(factor, steps[1].GetProperty("visual").GetProperty("factor").GetInt32());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("time-unit?a=90&b=60&c=3600")] // not a whole number of hours
    [InlineData("time-unit?a=3&b=3600&c=1")] // not next to each other
    [InlineData("time-unit?a=3&b=3600")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
