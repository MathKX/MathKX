using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A number outside brackets over the service (specs/089): questions, answers, steps, and visuals.</summary>
public sealed class FactorOutContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "algebra.factorizing.factor-out-large";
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
        Assert.Equal(("factor-out", "56x - 24"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([56, -24], new[] { "a", "b" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 8), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("8", "correct", "outside.correct")]
    [InlineData("4", "incorrect", "outside.smaller")]
    [InlineData("7", "incorrect", "outside.oneSide")]
    [InlineData("32", "incorrect", "outside.collected")]
    [InlineData("-8", "incorrect", "outside.sign")]
    [InlineData("5", "incorrect", "outside.generic")]
    [InlineData("?", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "1" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((56, -24), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("factor-box", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(56, partial.GetProperty("visual").GetProperty("a").GetInt32());
        Assert.Equal(-24, partial.GetProperty("visual").GetProperty("b").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(7, last.GetProperty("visual").GetProperty("first").GetInt32());
        Assert.Equal(-3, last.GetProperty("visual").GetProperty("last").GetInt32());
        Assert.Equal(8, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("factor-out?a=24&b=36")]
    [InlineData("factor-out?a=18&b=-12")]
    [InlineData("factor-out?a=6&b=18")]
    [InlineData("factor-out?a=7&b=12")]
    [InlineData("factor-out?a=12&b=0")]
    [InlineData("factor-out?a=12")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
