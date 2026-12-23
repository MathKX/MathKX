using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The volume of a cylinder over the service (specs/079): questions, answers, steps, and visuals.</summary>
public sealed class CylinderContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "geometry.cylinder-volume.cylinder-volume-large";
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
        Assert.Equal(("cylinder-volume", "volume(cylinder, diameter 10, height 13)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([10, 13, 1], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", 102050), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
        Assert.Equal(100, answer.GetProperty("denominator").GetInt32());
    }

    [Theory]
    [InlineData("1020.5", "correct", "cyl.correct")]
    [InlineData("1020,5 cm³", "correct", "cyl.correct")]
    [InlineData("408.2", "incorrect", "cyl.side")]
    [InlineData("204.1", "incorrect", "cyl.once")]
    [InlineData("78.5", "incorrect", "cyl.base")]
    [InlineData("4082", "incorrect", "cyl.diameter")]
    [InlineData("0", "incorrect", "cyl.generic")]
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
            Assert.Equal((10, 13), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/2");
        Assert.Equal(("cylinder-base", 4, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(5, partial.GetProperty("visual").GetProperty("radius").GetInt32());
        Assert.Equal("78.5", partial.GetProperty("visual").GetProperty("bottom").GetString());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/3");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal("1020.5", last.GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("cylinder-volume?a=4&b=4&c=2")]
    [InlineData("cylinder-volume?a=7&b=8&c=1")]
    [InlineData("cylinder-volume?a=5&b=8&c=3")]
    [InlineData("cylinder-volume?a=5&b=8")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
