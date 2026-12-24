using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Two equations with two unknowns over the service (specs/092): questions, answers, steps, and visuals.</summary>
public sealed class EquationPairContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "algebra.equation-pairs.equation-pair-large";
    private const string Question = $"/api/instances/{Family}/1/4";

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
        Assert.Equal(("equation-pair", "5x + y = 31, 2x + y = 16, x = ?"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([5, 2, 31, 16], new[] { "a", "b", "c", "d" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 5), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("5", "correct", "pair.correct")]
    [InlineData("6", "incorrect", "pair.other")]
    [InlineData("15", "incorrect", "pair.undivided")]
    [InlineData("47", "incorrect", "pair.wrongway")]
    [InlineData("8", "incorrect", "pair.ignored")]
    [InlineData("7", "incorrect", "pair.generic")]
    [InlineData("?", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "4" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((5, 2), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("equation-columns", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal("subtract", partial.GetProperty("visual").GetProperty("combine").GetString());
        Assert.Equal(3, partial.GetProperty("visual").GetProperty("count").GetInt32());
        Assert.Equal(15, partial.GetProperty("visual").GetProperty("amount").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(5, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("equation-pair?a=1&b=-1&c=12&d=4")]
    [InlineData("equation-pair?a=3&b=2&c=19&d=14")]
    [InlineData("equation-pair?a=6&b=1&c=34&d=9")]
    [InlineData("equation-pair?a=1&b=-1&c=10")]
    [InlineData("equation-pair?a=1&b=-1")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
