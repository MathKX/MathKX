using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The speed from a distance and a time over the service (specs/081): questions, answers, steps, and visuals.</summary>
public sealed class TravelSpeedContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "numbers.travel-speed.travel-speed-large";
    private const string Question = $"/api/instances/{Family}/1/3";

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
        Assert.Equal(("travel-speed", "speed(210 km, 3.5 h)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([210, 7], new[] { "a", "b" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", 6000), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
        Assert.Equal(100, answer.GetProperty("denominator").GetInt32());
    }

    [Theory]
    [InlineData("60", "correct", "kmh.correct")]
    [InlineData("60 km/t", "correct", "kmh.correct")]
    [InlineData("30", "incorrect", "kmh.half")]
    [InlineData("70", "incorrect", "kmh.rounded")]
    [InlineData("63,64", "incorrect", "kmh.minutes")]
    [InlineData("735", "incorrect", "kmh.multiplied")]
    [InlineData("206,5", "incorrect", "kmh.subtracted")]
    [InlineData("0,0167", "incorrect", "kmh.swapped")]
    [InlineData("600", "incorrect", "kmh.point")]
    [InlineData("50", "incorrect", "kmh.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "3" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((210, 7), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("road-speed", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal("3.5", partial.GetProperty("visual").GetProperty("hours").GetString());
        Assert.Equal(7, partial.GetProperty("visual").GetProperty("halves").GetInt32());
        Assert.Equal(30, partial.GetProperty("visual").GetProperty("each").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(60, last.GetProperty("visual").GetProperty("speed").GetInt32());
        Assert.Equal(60, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("travel-speed?a=200&b=6")]
    [InlineData("travel-speed?a=90&b=3")]
    [InlineData("travel-speed?a=180&b=6&c=1")]
    [InlineData("travel-speed?a=180")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
