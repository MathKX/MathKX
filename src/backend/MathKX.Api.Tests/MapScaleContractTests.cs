using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A length from the scale of a map or a drawing over the service (specs/082): questions, answers, steps, and visuals.</summary>
public sealed class MapScaleContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "numbers.map-scale.map-scale-medium";
    private const string Question = $"/api/instances/{Family}/1/6";

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Fact]
    public async Task An_instance_carries_its_numbers_and_its_answer_is_asked_for_separately()
    {
        var root = await Get(Question);
        Assert.Equal(("map-scale", "real(paper 8 cm, scale 1:50000)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([8, 50000, 1], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", 400), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
        Assert.Equal(100, answer.GetProperty("denominator").GetInt32());
    }

    [Theory]
    [InlineData("4", "correct", "scale.correct")]
    [InlineData("4,00", "correct", "scale.correct")]
    [InlineData("400000", "incorrect", "scale.unit")]
    [InlineData("4000", "incorrect", "scale.unit")]
    [InlineData("0,5", "incorrect", "scale.one")]
    [InlineData("16", "incorrect", "scale.divided")]
    [InlineData("8,5", "incorrect", "scale.added")]
    [InlineData("40", "incorrect", "scale.point")]
    [InlineData("7", "incorrect", "scale.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "6" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((8, 50000), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("scale-ruler", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(8, partial.GetProperty("visual").GetProperty("paper").GetInt32());
        Assert.Equal("0.5", partial.GetProperty("visual").GetProperty("each").GetString());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal("4", last.GetProperty("visual").GetProperty("real").GetString());
        Assert.Equal("4", last.GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("map-scale?a=5&b=50000&c=1")]
    [InlineData("map-scale?a=8&b=100000&c=1")]
    [InlineData("map-scale?a=8&b=50000&c=3")]
    [InlineData("map-scale?a=8&b=50000")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
