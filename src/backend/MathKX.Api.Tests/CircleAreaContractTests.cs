using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The area of a circle over the service (specs/077): questions, answers, steps, and visuals.</summary>
public sealed class CircleAreaContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.circle-area.circle-area-small"; // seed 1 gives a radius of 5
    private const string Large = "geometry.circle-area.circle-area-large"; // seed 1 gives a diameter of 16

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "area(circle, radius 5)", 5, 2, 7850)]
    [InlineData(Large, "area(circle, diameter 16)", 16, 1, 20096)]
    public async Task An_instance_carries_the_length_and_its_answer_is_asked_for_separately(string definition, string prompt, int a, int b, int answerInHundredths)
    {
        var root = await Get($"/api/instances/{definition}/1/1");
        Assert.Equal(("circle-area", prompt, a, b), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString(), root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        var answer = (await Get($"/api/instances/{definition}/1/1/answer")).GetProperty("answer");
        Assert.Equal(("decimal", answerInHundredths, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("78,5", "correct", "carea.correct")]
    [InlineData("78.5 cm²", "correct", "carea.correct")]
    [InlineData("31,4", "incorrect", "carea.circumference")]
    [InlineData("15,7", "incorrect", "carea.once")]
    [InlineData("314", "incorrect", "carea.diameter")]
    [InlineData("25", "incorrect", "carea.pi")]
    [InlineData("75", "incorrect", "carea.three")]
    [InlineData("7,85", "incorrect", "carea.point")]
    [InlineData("80", "incorrect", "carea.generic")]
    [InlineData("78,54", "incorrect", "carea.near")]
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
    public async Task The_help_lays_out_the_pieces_and_names_the_area_last()
    {
        var pieces = await Get($"/api/instances/{Large}/1/1/steps/help/2");
        Assert.Equal(("circle-sectors", 4, false), (pieces.GetProperty("representation").GetString(), pieces.GetProperty("count").GetInt32(), pieces.GetProperty("reveals").GetBoolean()));
        Assert.Equal((8, "25.12"), (pieces.GetProperty("visual").GetProperty("radius").GetInt32(), pieces.GetProperty("visual").GetProperty("half").GetString()));
        Assert.False(pieces.GetProperty("visual").TryGetProperty("x", out _));
        Assert.Equal("200.96", (await Get($"/api/instances/{Large}/1/1/steps/help/3")).GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("circle-area?a=7&b=1")]
    [InlineData("circle-area?a=10&b=2")]
    [InlineData("circle-area?a=5&b=3")]
    [InlineData("circle-area?a=5&b=2&c=1")]
    [InlineData("circle-area?a=5")]
    public async Task Lengths_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
