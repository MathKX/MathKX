using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The circumference of a circle over the service (specs/076): questions, answers, steps, and visuals.</summary>
public sealed class CircleCircumferenceContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.circle-circumference.circle-small"; // seed 1 gives a diameter of 5
    private const string Medium = "geometry.circle-circumference.circle-medium"; // seed 1 gives a diameter of 18
    private const string Large = "geometry.circle-circumference.circle-large"; // seed 1 gives a radius of 9

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "circumference(diameter 5)", 5, 1, 1570)]
    [InlineData(Medium, "circumference(diameter 18)", 18, 1, 5652)]
    [InlineData(Large, "circumference(radius 9)", 9, 2, 5652)]
    public async Task An_instance_carries_the_length_and_its_answer_is_asked_for_separately(string definition, string prompt, int a, int b, int answerInHundredths)
    {
        var root = await Get($"/api/instances/{definition}/1/1");
        Assert.Equal(("circle-circumference", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/1/answer")).GetProperty("answer");
        Assert.Equal(("decimal", answerInHundredths, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("15,7", "correct", "circ.correct")]
    [InlineData("15.70", "correct", "circ.correct")]
    [InlineData("7,85", "incorrect", "circ.radius")]
    [InlineData("31,4", "incorrect", "circ.doubled")]
    [InlineData("19,625", "incorrect", "circ.area")]
    [InlineData("15", "incorrect", "circ.three")]
    [InlineData("8,14", "incorrect", "circ.added")]
    [InlineData("157", "incorrect", "circ.point")]
    [InlineData("15,71", "incorrect", "circ.near")]
    [InlineData("20", "incorrect", "circ.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Small, version = 1, seed = "1" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_the_diameter_and_names_the_circumference_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/1/steps/help/0");
        Assert.Equal(("circle-unroll", 4, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("diameter", out _));
        var line = (await Get($"/api/instances/{Large}/1/1/steps/help/2")).GetProperty("visual");
        Assert.Equal((18, 54), (line.GetProperty("diameter").GetInt32(), line.GetProperty("three").GetInt32()));
        Assert.False(line.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/1/steps/help/3");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal("56.52", closing.GetProperty("visual").GetProperty("x").GetString());
        Assert.Equal(3, (await Get($"/api/instances/{Small}/1/1/steps/help/0")).GetProperty("count").GetInt32()); // the diameter is given
    }

    [Theory]
    [InlineData("circle-circumference?a=4&b=1")]
    [InlineData("circle-circumference?a=31&b=1")]
    [InlineData("circle-circumference?a=16&b=2")]
    [InlineData("circle-circumference?a=5&b=3")]
    [InlineData("circle-circumference?a=5&b=1&c=1")]
    [InlineData("circle-circumference?a=5")]
    public async Task Lengths_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
