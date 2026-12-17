using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Adding and subtracting with negative numbers over the service (specs/015): questions, validation, steps, and visuals.</summary>
public sealed class NegativeNumbersContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Difference = "numbers.negative-numbers.subtract-to-below-zero"; // seed 1 draws 2 − 4
    private const string Sum = "numbers.adding-negative-numbers.add-a-negative"; // seed 1 draws 7 + (−4)

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Difference, "integer-difference", "2 − 4", 2, 4)]
    [InlineData(Sum, "integer-sum", "7 + (−4)", 7, -4)]
    public async Task An_instance_names_its_form_and_never_its_answer(string definition, string form, string prompt, int a, int b)
    {
        var root = await Get($"/api/instances/{definition}/1/1");
        Assert.Equal(form, root.GetProperty("form").GetString());
        Assert.Equal(prompt, root.GetProperty("prompt").GetString());
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.Equal(["number-line"], root.GetProperty("representations").GetProperty("help").EnumerateArray().Select(e => e.GetString()));
        Assert.False(root.TryGetProperty("x", out _));
        Assert.False(root.TryGetProperty("sum", out _));
    }

    [Theory]
    [InlineData("-2", "correct", "diff.correct")]
    [InlineData("−2", "correct", "diff.correct")]
    [InlineData("2", "incorrect", "diff.sign")]
    [InlineData("6", "incorrect", "diff.direction")]
    [InlineData("to", "invalid-response", "invalid.notAnInteger")]
    public async Task Only_a_correct_result_carries_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Difference, version = 1, seed = "1" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(status, result.RootElement.GetProperty("status").GetString());
        Assert.Equal(code, result.RootElement.GetProperty("code").GetString());
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_number_line_help_names_the_answer_in_the_last_step_only()
    {
        for (var index = 0; index < 3; index++)
        {
            var step = await Get($"/api/instances/{Sum}/1/1/steps/help/{index}");
            Assert.Equal("number-line", step.GetProperty("representation").GetString());
            Assert.Equal(3, step.GetProperty("count").GetInt32());
            Assert.Equal(index == 2, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == 2, step.GetProperty("visual").TryGetProperty("x", out _));
        }
    }

    [Theory]
    [InlineData("number-line-sum", 5, -3, 2)]
    [InlineData("number-line-difference", 4, -2, 6)]
    [InlineData("number-line-difference", -3, 2, -5)]
    public async Task A_lesson_number_line_uses_its_own_operation(string type, int a, int b, int x)
    {
        var root = await Get($"/api/visuals/{type}?a={a}&b={b}");
        Assert.Equal(x, root.GetProperty("steps").EnumerateArray().Last().GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task The_explorer_serves_every_place_on_the_line()
    {
        var root = await Get("/api/visuals/number-line-explorer?start=3");
        Assert.Equal(3, root.GetProperty("start").GetInt32());
        var states = root.GetProperty("states").EnumerateArray().ToList();
        Assert.Equal(21, states.Count);
        Assert.Equal((-10, 13, "left"), Place(states[0]));
        Assert.Equal((3, 0, "none"), Place(states[13]));
        Assert.Equal((10, 7, "right"), Place(states[^1]));

        static (int, int, string?) Place(JsonElement s) => (s.GetProperty("position").GetInt32(), s.GetProperty("steps").GetInt32(), s.GetProperty("direction").GetString());
    }

    [Theory]
    [InlineData("number-line-explorer?start=11")]
    [InlineData("number-line-explorer")]
    [InlineData("number-line-sum?a=5&b=0")]
    [InlineData("number-line-sum?a=8&b=5")]
    [InlineData("number-line-difference?a=-8&b=5")]
    public async Task Values_the_line_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
