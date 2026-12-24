using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Dividing larger numbers over the service (specs/098): questions, answers, steps, and visuals.</summary>
public sealed class TwoDigitQuotientContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "numbers.dividing-larger-numbers.two-digit-quotient-medium";
    private const string Question = $"/api/instances/{Family}/1/15";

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
        Assert.Equal(("two-digit-quotient", "92 : 4"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([92, 4], new[] { "a", "b" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 23), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("23", "correct", "twoquot.correct")]
    [InlineData("368", "incorrect", "twoquot.times")]
    [InlineData("20", "incorrect", "twoquot.part")]
    [InlineData("203", "incorrect", "twoquot.joined")]
    [InlineData("13", "incorrect", "twoquot.ten")]
    [InlineData("24", "incorrect", "twoquot.near")]
    [InlineData("50", "incorrect", "twoquot.generic")]
    [InlineData("?", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "15" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((92, 4), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("split-quotient", 4, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(80, partial.GetProperty("visual").GetProperty("large").GetInt32());
        Assert.Equal(20, partial.GetProperty("visual").GetProperty("tens").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/3");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(23, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("two-digit-quotient?a=80&b=4")]
    [InlineData("two-digit-quotient?a=85&b=6")]
    [InlineData("two-digit-quotient?a=1001&b=7")]
    [InlineData("two-digit-quotient?a=84")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
