using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The time from a distance and a speed over the service (specs/080): questions, answers, steps, and visuals.</summary>
public sealed class TravelTimeContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "numbers.travel-time.travel-time-large";
    private const string Question = $"/api/instances/{Family}/1/1";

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
        Assert.Equal(("travel-time", "time(315 km, 90 km/h)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([315, 90], new[] { "a", "b" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", 350), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
        Assert.Equal(100, answer.GetProperty("denominator").GetInt32());
    }

    [Theory]
    [InlineData("3,5", "correct", "trip.correct")]
    [InlineData("3.5 timer", "correct", "trip.correct")]
    [InlineData("3,3", "incorrect", "trip.minutes")]
    [InlineData("3", "incorrect", "trip.rounded")]
    [InlineData("225", "incorrect", "trip.subtracted")]
    [InlineData("0,29", "incorrect", "trip.swapped")]
    [InlineData("35", "incorrect", "trip.point")]
    [InlineData("7", "incorrect", "trip.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "1" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((315, 90), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("road-hours", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(90, partial.GetProperty("visual").GetProperty("hour").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(3, last.GetProperty("visual").GetProperty("whole").GetInt32());
        Assert.Equal(45, last.GetProperty("visual").GetProperty("rest").GetInt32());
        Assert.Equal("3.5", last.GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("travel-time?a=200&b=60")]
    [InlineData("travel-time?a=40&b=20")]
    [InlineData("travel-time?a=180&b=60&c=1")]
    [InlineData("travel-time?a=180")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
