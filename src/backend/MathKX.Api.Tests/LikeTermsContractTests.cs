using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Collecting like terms over the service (specs/087): questions, answers, steps, and visuals.</summary>
public sealed class LikeTermsContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "algebra.like-terms.like-terms-medium";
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
        Assert.Equal(("like-terms", "9x + 2 - 5x = ?x + 2"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([9, 2, -5], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 4), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("4", "correct", "liketerms.correct")]
    [InlineData("6", "incorrect", "liketerms.constant")]
    [InlineData("14", "incorrect", "liketerms.added")]
    [InlineData("-4", "incorrect", "liketerms.sign")]
    [InlineData("45", "incorrect", "liketerms.multiplied")]
    [InlineData("9", "incorrect", "liketerms.one")]
    [InlineData("3", "incorrect", "liketerms.generic")]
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
            Assert.Equal((9, 2), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/2");
        Assert.Equal(("x-tiles", 4, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(1, partial.GetProperty("visual").GetProperty("grouped").GetInt32());
        Assert.Equal(5, partial.GetProperty("visual").GetProperty("crossed").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/3");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(-5, last.GetProperty("visual").GetProperty("c").GetInt32());
        Assert.Equal(4, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("like-terms?a=2&b=3&c=2")]
    [InlineData("like-terms?a=3&b=8&c=5")]
    [InlineData("like-terms?a=11&b=4&c=5")]
    [InlineData("like-terms?a=5&b=3&c=-4")]
    [InlineData("like-terms?a=3&b=4")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
