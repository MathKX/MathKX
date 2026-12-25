using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>An area in another unit over the service (specs/106): questions, answers, steps, and visuals.</summary>
public sealed class AreaUnitContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "geometry.area-units.area-two-steps";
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
        Assert.Equal(("area-unit", "areaunit(12, 1000, 10)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([12, 1000, 10], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 120000), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("120000", "correct", "areaunit.correct")]
    [InlineData("120 000", "correct", "areaunit.correct")]
    [InlineData("1200", "incorrect", "areaunit.length")]
    [InlineData("12", "incorrect", "areaunit.same")]
    [InlineData("12000", "incorrect", "areaunit.factor")]
    [InlineData("5", "incorrect", "areaunit.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "3" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((12, 1000), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("area-grid", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(100, partial.GetProperty("visual").GetProperty("side").GetInt32());
        Assert.Equal(10000, partial.GetProperty("visual").GetProperty("squares").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(120000, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("area-unit?a=350&b=10&c=100")]
    [InlineData("area-unit?a=3&b=1000&c=1")]
    [InlineData("area-unit?a=10&b=100&c=10")]
    [InlineData("area-unit?a=3&b=7&c=10")]
    [InlineData("area-unit?a=3&b=100")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
