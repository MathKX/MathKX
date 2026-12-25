using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The angles of a polygon over the service (specs/102): questions, answers, steps, and visuals.</summary>
public sealed class PolygonAnglesContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Family = "geometry.polygon-angles.polygon-last";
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
        Assert.Equal(("polygon-angles", "polygon(6 sides, last after 550)"), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal([6, 550], new[] { "a", "b" }.Select(name => root.GetProperty(name).GetInt32()));
        var answer = (await Get($"{Question}/answer")).GetProperty("answer");
        Assert.Equal(("integer", 170), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("170", "correct", "polygon.correct")]
    [InlineData("170°", "correct", "polygon.correct")]
    [InlineData("4", "incorrect", "polygon.triangles")]
    [InlineData("720", "incorrect", "polygon.sum")]
    [InlineData("550", "incorrect", "polygon.known")]
    [InlineData("530", "incorrect", "polygon.all")]
    [InlineData("350", "incorrect", "polygon.count")]
    [InlineData("120", "incorrect", "polygon.even")]
    [InlineData("171", "incorrect", "polygon.generic")]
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
            Assert.Equal((6, 550), (result.RootElement.GetProperty("values").GetProperty("a").GetInt32(), result.RootElement.GetProperty("values").GetProperty("b").GetInt32()));
        }
    }

    [Fact]
    public async Task The_help_names_the_answer_on_its_last_step_only()
    {
        var partial = await Get($"{Question}/steps/help/1");
        Assert.Equal(("polygon-fan", 3, false), (partial.GetProperty("representation").GetString(), partial.GetProperty("count").GetInt32(), partial.GetProperty("reveals").GetBoolean()));
        Assert.Equal(6, partial.GetProperty("visual").GetProperty("sides").GetInt32());
        Assert.Equal(4, partial.GetProperty("visual").GetProperty("triangles").GetInt32());
        Assert.Equal(720, partial.GetProperty("visual").GetProperty("altogether").GetInt32());
        Assert.False(partial.GetProperty("visual").TryGetProperty("x", out _));
        var last = await Get($"{Question}/steps/help/2");
        Assert.True(last.GetProperty("reveals").GetBoolean());
        Assert.Equal(170, last.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("polygon-angles?a=3&b=0")]
    [InlineData("polygon-angles?a=7&b=1")]
    [InlineData("polygon-angles?a=5&b=432")]
    [InlineData("polygon-angles?a=6")]
    public async Task Numbers_the_working_does_not_take_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
