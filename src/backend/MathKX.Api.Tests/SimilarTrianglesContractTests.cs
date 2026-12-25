using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Sides of similar triangles over the service (specs/099): questions, answers, steps, and visuals.</summary>
public sealed class SimilarTrianglesContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "geometry.similar-triangles.similar-triangles-small";
    private const string Question = $"/api/instances/{Family}/1/9";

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
        Assert.Equal(("similar-triangles", "similar(3, 5, 12)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([3, 5, 12], new[] { "a", "b", "c" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 20), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("20", "correct", "similar.correct")]
    [InlineData("20 cm", "correct", "similar.correct")]
    [InlineData("14", "incorrect", "similar.added")]
    [InlineData("4", "incorrect", "similar.factor")]
    [InlineData("12", "incorrect", "similar.given")]
    [InlineData("60", "incorrect", "similar.product")]
    [InlineData("50", "incorrect", "similar.generic")]
    [InlineData("?", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Family, version = 1, seed = "9" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
        if (status != "invalid-response")
        {
            Assert.Equal((3, 5), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("similar-pair", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(12, partial.GetProperty("visual").GetProperty("c").GetInt32());
        Assert.Equal("4", partial.GetProperty("visual").GetProperty("times").GetString());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(20, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("similar-triangles?a=4&b=4&c=8")]
    [InlineData("similar-triangles?a=4&b=6&c=10")]
    [InlineData("similar-triangles?a=61&b=6&c=122")]
    [InlineData("similar-triangles?a=4&b=6")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
