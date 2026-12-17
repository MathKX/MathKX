using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A part of a number, and percent, over the service (specs/017): questions, answers, steps, and visuals.</summary>
public sealed class PercentContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Share = "numbers.fraction-of-a-number.several-parts"; // seed 10 draws 2/3 of 9
    private const string Grid = "numbers.percent.read-a-grid"; // seed 6 colours 24 squares
    private const string Convert = "numbers.percent.fraction-as-percent"; // seed 13 draws 2/5 = ? %
    private const string Percent = "numbers.percent-of-a-number.several-parts"; // seed 14 draws 75 % of 28

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Share, "10", "fraction-of", "2/3 · 9", 2, 3, 9, 6)]
    [InlineData(Grid, "6", "hundred-grid", "? %", 24, 100, null, 24)]
    [InlineData(Convert, "13", "fraction-percent", "2/5 = ? %", 2, 5, null, 40)]
    [InlineData(Percent, "14", "percent-of", "75 % · 28", 75, 28, null, 21)]
    public async Task An_instance_names_its_form_and_its_answer_is_asked_for_separately(string definition, string seed, string form, string prompt, int a, int b, int? c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal((form, prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.Equal(c, root.TryGetProperty("c", out var third) ? third.GetInt32() : null);
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Convert, "13", "40 %", "correct", "convert.correct")]
    [InlineData(Convert, "13", "40", "correct", "convert.correct")]
    [InlineData(Convert, "13", "20%", "incorrect", "convert.onePart")]
    [InlineData(Percent, "14", "21", "correct", "percent.correct")]
    [InlineData(Percent, "14", "21 %", "invalid-response", "invalid.notAnInteger")]
    public async Task Only_an_answer_in_percent_may_have_the_sign(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData(Share, "10", "part-bar", 3)]
    [InlineData(Grid, "6", "hundred-grid", 3)]
    [InlineData(Convert, "13", "percent-bar", 3)]
    [InlineData(Percent, "14", "percent-bar", 4)]
    public async Task The_help_names_the_answer_in_the_last_step_only(string definition, string seed, string representation, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var step = await Get($"/api/instances/{definition}/1/{seed}/steps/help/{index}");
            Assert.Equal((representation, count), (step.GetProperty("representation").GetString(), step.GetProperty("count").GetInt32()));
            Assert.Equal(index == count - 1, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == count - 1, step.GetProperty("visual").TryGetProperty("x", out _));
        }
    }

    [Theory]
    [InlineData("fraction-of?a=2&b=5&c=20", 8)]
    [InlineData("fraction-percent?a=3&b=4", 75)]
    [InlineData("percent-of?a=60&b=30", 18)]
    public async Task A_lesson_visual_steps_to_its_own_answer(string query, int x)
    {
        var root = await Get($"/api/visuals/{query}");
        Assert.Equal(query.Contains("&c=", StringComparison.Ordinal), root.TryGetProperty("c", out _));
        Assert.Equal(x, root.GetProperty("steps").EnumerateArray().Last().GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task The_explorers_say_what_they_can_draw()
    {
        var grid = await Get("/api/visuals/percent-explorer?coloured=25");
        Assert.Equal((25, 100), (grid.GetProperty("coloured").GetInt32(), grid.GetProperty("squares").GetInt32()));

        var bar = await Get("/api/visuals/percent-bar-explorer?whole=40");
        Assert.Equal(40, bar.GetProperty("whole").GetInt32());
        var states = bar.GetProperty("states").EnumerateArray().Select(s => (s.GetProperty("percent").GetInt32(), s.GetProperty("value").GetInt32())).ToList();
        Assert.Equal(11, states.Count);
        Assert.Equal([(0, 0), (30, 12), (100, 40)], [states[0], states[3], states[10]]);
    }

    [Theory]
    [InlineData("percent-explorer")]
    [InlineData("percent-explorer?coloured=101")]
    [InlineData("percent-bar-explorer?whole=45")]
    [InlineData("percent-bar-explorer?whole=210")]
    [InlineData("fraction-of?a=1&b=4")]
    [InlineData("fraction-of?a=1&b=4&c=13")]
    [InlineData("fraction-percent?a=1&b=3")]
    [InlineData("fraction-percent?a=1&b=4&c=12")]
    [InlineData("percent-of?a=15&b=80")]
    [InlineData("percent-of?a=25&b=30")]
    public async Task Values_the_figures_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
