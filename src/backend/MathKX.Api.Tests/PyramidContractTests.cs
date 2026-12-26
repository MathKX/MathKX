using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The volume of a pyramid over the service (specs/107): questions, answers, steps, and visuals.</summary>
public sealed class PyramidContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "geometry.pyramid-volume.pyramid-rectangle";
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
        Assert.Equal(("pyramid-volume", "pyramid(8, 6, 9)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([8, 6, 9], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 144), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("144", "correct", "pyramid.correct")]
    [InlineData("144 cm³", "correct", "pyramid.correct")]
    [InlineData("432", "incorrect", "pyramid.box")]
    [InlineData("216", "incorrect", "pyramid.half")]
    [InlineData("48", "incorrect", "pyramid.base")]
    [InlineData("23", "incorrect", "pyramid.added")]
    [InlineData("5", "incorrect", "pyramid.generic")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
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
            Assert.Equal((8, 6), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("pyramid-box", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(48, partial.GetProperty("visual").GetProperty("base").GetInt32());
        Assert.Equal(432, partial.GetProperty("visual").GetProperty("box").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(144, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("pyramid-volume?a=5&b=4&c=7")]
    [InlineData("pyramid-volume?a=4&b=6&c=9")]
    [InlineData("pyramid-volume?a=6&b=4&c=3")]
    [InlineData("pyramid-volume?a=2&b=2&c=12")]
    [InlineData("pyramid-volume?a=6&b=4")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
