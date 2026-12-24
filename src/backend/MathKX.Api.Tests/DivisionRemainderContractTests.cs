using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Division with a remainder over the service (specs/097): questions, answers, steps, and visuals.</summary>
public sealed class DivisionRemainderContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "numbers.division-with-remainder.division-remainder-medium";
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
        Assert.Equal(("division-remainder", "remainder(61, 8)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([61, 8], new[] { "a", "b" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 5), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("5", "correct", "rem.correct")]
    [InlineData("7", "incorrect", "rem.count")]
    [InlineData("56", "incorrect", "rem.used")]
    [InlineData("13", "incorrect", "rem.large")]
    [InlineData("0", "incorrect", "rem.none")]
    [InlineData("3", "incorrect", "rem.missing")]
    [InlineData("1", "incorrect", "rem.generic")]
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
            Assert.Equal((61, 8), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("remainder-bar", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(61, partial.GetProperty("visual").GetProperty("a").GetInt32());
        Assert.Equal(56, partial.GetProperty("visual").GetProperty("used").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(5, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("division-remainder?a=15&b=5")]
    [InlineData("division-remainder?a=12&b=5")]
    [InlineData("division-remainder?a=101&b=5")]
    [InlineData("division-remainder?a=17")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
