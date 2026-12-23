using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The interest on an amount over the service (specs/083): questions, answers, steps, and visuals.</summary>
public sealed class SimpleInterestContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "numbers.simple-interest.simple-interest-small";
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
        Assert.Equal(("simple-interest", "interest(1500 kr, 2%, 36 months)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([1500, 2, 36], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", 9000), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
        Assert.Equal(100, answer.GetProperty("denominator").GetInt32());
    }

    [Theory]
    [InlineData("90", "correct", "interest.correct")]
    [InlineData("90 kr", "correct", "interest.correct")]
    [InlineData("30", "incorrect", "interest.year")]
    [InlineData("1590", "incorrect", "interest.total")]
    [InlineData("91,81", "incorrect", "interest.compound")]
    [InlineData("6", "incorrect", "interest.rate")]
    [InlineData("9000", "incorrect", "interest.hundred")]
    [InlineData("9", "incorrect", "interest.point")]
    [InlineData("7", "incorrect", "interest.generic")]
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
            Assert.Equal((1500, 2), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("interest-bar", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(3, partial.GetProperty("visual").GetProperty("years").GetInt32());
        Assert.Equal(30, partial.GetProperty("visual").GetProperty("year").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(90, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("simple-interest?a=1000&b=2&c=36")]
    [InlineData("simple-interest?a=1500&b=9&c=36")]
    [InlineData("simple-interest?a=1500&b=2&c=12")]
    [InlineData("simple-interest?a=1500&b=2")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
