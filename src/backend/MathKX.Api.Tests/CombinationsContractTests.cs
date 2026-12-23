using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The number of combinations over the service (specs/084): questions, answers, steps, and visuals.</summary>
public sealed class CombinationsContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "statistics.counting-combinations.combinations-large";
    private const string Question = $"/api/instances/{Family}/1/2";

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
        Assert.Equal(("combinations", "ways(5 sweaters, 4 trousers, 4 hats)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([5, 4, 4], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 80), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("80", "correct", "combo.correct")]
    [InlineData("13", "incorrect", "combo.added")]
    [InlineData("5", "incorrect", "combo.one")]
    [InlineData("20", "incorrect", "combo.pair")]
    [InlineData("24", "incorrect", "combo.partly")]
    [InlineData("160", "incorrect", "combo.twice")]
    [InlineData("79", "incorrect", "combo.generic")]
    [InlineData("?", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "2" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((5, 4), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("choice-grid", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(5, partial.GetProperty("visual").GetProperty("first").GetInt32());
        Assert.Equal(20, partial.GetProperty("visual").GetProperty("pair").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(4, last.GetProperty("visual").GetProperty("third").GetInt32());
        Assert.Equal(80, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("combinations?a=2&b=2&c=1")]
    [InlineData("combinations?a=4&b=3&c=5")]
    [InlineData("combinations?a=10&b=3&c=1")]
    [InlineData("combinations?a=4&b=3")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
