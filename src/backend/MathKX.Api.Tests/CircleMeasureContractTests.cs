using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A circle's diameter or radius from its circumference over the service (specs/078): questions, answers, steps, and visuals.</summary>
public sealed class CircleMeasureContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.circle-diameter.circle-diameter-small";
    private const string Large = "geometry.circle-diameter.circle-diameter-large";

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, 3, "diameter(circle, circumference 18.84)", 1884, 1, 6)]
    [InlineData(Large, 2, "radius(circle, circumference 69.08)", 6908, 2, 11)]
    public async Task An_instance_carries_the_circumference_and_its_answer_is_asked_for_separately(string definition, int seed, string prompt, int a, int b, int expected)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("circle-diameter", prompt, a, b), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString(), root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", expected * 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32() * 100 / answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData("11", "correct", "cdiam.correct")]
    [InlineData("11 cm", "correct", "cdiam.correct")]
    [InlineData("22", "incorrect", "cdiam.other")]
    [InlineData("110", "incorrect", "cdiam.point")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "2" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((6908, 2), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_finds_the_diameter_and_names_the_radius_last()
    {
        var diameter = await Get($"/api/instances/{Large}/1/2/steps/help/2");
        Assert.Equal(("circle-measure", 4, false, 22), (diameter.GetProperty("representation").GetString(), diameter.GetProperty("count").GetInt32(), diameter.GetProperty("reveals").GetBoolean(), diameter.GetProperty("visual").GetProperty("diameter").GetInt32()));
        Assert.False(diameter.GetProperty("visual").TryGetProperty("x", out _));
        Assert.Equal(11, (await Get($"/api/instances/{Large}/1/2/steps/help/3")).GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("circle-diameter?a=3000&b=1")]
    [InlineData("circle-diameter?a=2198&b=2")]
    [InlineData("circle-diameter?a=3140&b=3")]
    [InlineData("circle-diameter?a=3140&b=1&c=1")]
    [InlineData("circle-diameter?a=3140")]
    public async Task A_circumference_the_working_does_not_take_is_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
