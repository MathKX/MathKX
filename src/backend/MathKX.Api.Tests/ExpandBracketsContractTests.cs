using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Expanding brackets over the service (specs/088): questions, answers, steps, and visuals.</summary>
public sealed class ExpandBracketsContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "algebra.expanding-brackets.expand-brackets-large";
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
        Assert.Equal(("expand-brackets", "-2(4x - 7)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([-2, 4, -7], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 14), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("14", "correct", "expand.correct")]
    [InlineData("-7", "incorrect", "expand.kept")]
    [InlineData("-9", "incorrect", "expand.added")]
    [InlineData("-14", "incorrect", "expand.sign")]
    [InlineData("-8", "incorrect", "expand.before")]
    [InlineData("6", "incorrect", "expand.collected")]
    [InlineData("1", "incorrect", "expand.generic")]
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
            Assert.Equal((-2, 4), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("bracket-box", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(-2, partial.GetProperty("visual").GetProperty("a").GetInt32());
        Assert.Equal(-8, partial.GetProperty("visual").GetProperty("first").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(-7, last.GetProperty("visual").GetProperty("c").GetInt32());
        Assert.Equal(14, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("expand-brackets?a=3&b=4&c=4")]
    [InlineData("expand-brackets?a=1&b=2&c=4")]
    [InlineData("expand-brackets?a=3&b=6&c=4")]
    [InlineData("expand-brackets?a=3&b=2&c=1")]
    [InlineData("expand-brackets?a=3&b=2")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
