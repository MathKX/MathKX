using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The distance from a speed and a time over the service (specs/052): questions, answers, steps, and visuals.</summary>
public sealed class DistanceContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.speed-distance.distance-small"; // seed 4 drives 40 km/h for 3 hours
    private const string Medium = "numbers.speed-distance.distance-medium"; // seed 188 drives 55 km/h for 4 hours
    private const string Large = "numbers.speed-distance.distance-large"; // seed 56 drives 75 km/h for 6 hours; seed 116 110 km/h for 4

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "4", "distance(40, 3)", 40, 3, 120)]
    [InlineData(Medium, "188", "distance(55, 4)", 55, 4, 220)]
    [InlineData(Large, "56", "distance(75, 6)", 75, 6, 450)]
    [InlineData(Large, "116", "distance(110, 4)", 110, 4, 440)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("distance", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("450", "correct", "distance.correct")]
    [InlineData("81", "incorrect", "distance.added")]
    [InlineData("75", "incorrect", "distance.speed")]
    [InlineData("12", "incorrect", "distance.generic")] // 75 is not shared by 6 in whole kilometres
    [InlineData("451", "incorrect", "distance.generic")]
    [InlineData("450 km", "correct", "distance.correct")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "56" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_cuts_the_road_into_hours_and_names_the_distance_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/56/steps/help/0");
        Assert.Equal(("distance-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((75, 6), (visual.GetProperty("speed").GetInt32(), visual.GetProperty("hours").GetInt32()));
        Assert.False(visual.TryGetProperty("km", out _));
        var each = await Get($"/api/instances/{Large}/1/56/steps/help/1");
        Assert.Equal(75, each.GetProperty("visual").GetProperty("km").GetInt32());
        Assert.False(each.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/56/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(450, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("distance?a=60&b=3", 180)]
    [InlineData("distance?a=45&b=2", 90)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("distance?a=62&b=3")]
    [InlineData("distance?a=60&b=1")]
    [InlineData("distance?a=60")]
    [InlineData("distance?a=60&b=3&c=3")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
