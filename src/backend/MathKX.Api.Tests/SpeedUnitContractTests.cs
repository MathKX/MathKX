using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A speed in another unit over the service (specs/103): questions, answers, steps, and visuals.</summary>
public sealed class SpeedUnitContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "numbers.speed-units.speed-unit-large";
    private const string Question = $"/api/instances/{Family}/1/8";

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
        Assert.Equal(("speed-unit", "speed(63 km/h in m/s)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([63, 2], new[] { "a", "b" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", 1750), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
        Assert.Equal(100, answer.GetProperty("denominator").GetInt32());
    }

    [Theory]
    [InlineData("17,5", "correct", "speedunit.correct")]
    [InlineData("226,8", "incorrect", "speedunit.way")]
    [InlineData("63 000", "incorrect", "speedunit.metres")]
    [InlineData("1050", "incorrect", "speedunit.minute")]
    [InlineData("63", "incorrect", "speedunit.same")]
    [InlineData("21", "incorrect", "speedunit.about")]
    [InlineData("175", "incorrect", "speedunit.point")]
    [InlineData("18", "incorrect", "speedunit.generic")]
    [InlineData("?", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "8" }, artifact = new { kind = "decimal", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((63, 2), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("speed-table", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal("63\u00a0000", partial.GetProperty("visual").GetProperty("metres").GetString());
        Assert.Equal(3600, partial.GetProperty("visual").GetProperty("seconds").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal("17.5", last.GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("speed-unit?a=100&b=2")]
    [InlineData("speed-unit?a=1&b=1")]
    [InlineData("speed-unit?a=51&b=1")]
    [InlineData("speed-unit?a=18&b=3")]
    [InlineData("speed-unit?a=18")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
