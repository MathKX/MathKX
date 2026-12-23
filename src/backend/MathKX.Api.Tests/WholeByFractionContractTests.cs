using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A whole number divided by a fraction over the service (specs/075): questions, answers, steps, and visuals.</summary>
public sealed class WholeByFractionContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-small"; // seed 4 asks 2 : 1/3
    private const string Medium = "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-medium"; // seed 1 asks 6 : 3/4
    private const string Large = "numbers.dividing-whole-numbers-by-fractions.whole-by-fraction-large"; // seed 2 asks 3 : 4/5

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, 4, "2 : 1/3 = ?", 2, 1, 3, 6)]
    [InlineData(Medium, 1, "6 : 3/4 = ?", 6, 3, 4, 8)]
    [InlineData(Large, 2, "3 : 4/5 = ?", 3, 4, 5, 15)]
    public async Task An_instance_carries_the_numbers_and_its_answer_is_asked_for_separately(string definition, int seed, string prompt, int a, int b, int c, int top)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("whole-by-fraction", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", top), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("15/4", "correct", "wfrac.correct")]
    [InlineData("30/8", "correct", "wfrac.correct")]
    [InlineData("15", "incorrect", "wfrac.parts")]
    [InlineData("12/5", "incorrect", "wfrac.multiplied")]
    [InlineData("3/4", "incorrect", "wfrac.numerator")]
    [InlineData("4/15", "incorrect", "wfrac.flipped")]
    [InlineData("11/5", "incorrect", "wfrac.subtracted")]
    [InlineData("3", "incorrect", "wfrac.wholes")]
    [InlineData("18/5", "incorrect", "wfrac.remainder")]
    [InlineData("4", "incorrect", "wfrac.generic")]
    [InlineData("3,75", "invalid-response", "invalid.notAFraction")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "2" }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_counts_the_parts_and_names_the_quotient_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/2/steps/help/0");
        Assert.Equal(("fit-bar", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var cut = (await Get($"/api/instances/{Large}/1/2/steps/help/1")).GetProperty("visual");
        Assert.Equal(15, cut.GetProperty("all").GetInt32());
        Assert.False(cut.TryGetProperty("x", out _));
        // With 1 above the line, the parts in all are the answer, and are kept back.
        Assert.False((await Get($"/api/instances/{Small}/1/4/steps/help/1")).GetProperty("visual").TryGetProperty("all", out _));
        var closing = await Get($"/api/instances/{Large}/1/2/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal("15/4", closing.GetProperty("visual").GetProperty("x").GetString());
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/whole-by-fraction?a=2&b=4&c=5")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var solved = steps[2].GetProperty("visual");
        Assert.Equal((2, 5, 4, 10, 2, 2), (solved.GetProperty("wholes").GetInt32(), solved.GetProperty("parts").GetInt32(), solved.GetProperty("size").GetInt32(), solved.GetProperty("all").GetInt32(), solved.GetProperty("times").GetInt32(), solved.GetProperty("rest").GetInt32()));
        Assert.Equal(("10/4", "5/2"), (solved.GetProperty("x").GetString(), solved.GetProperty("lowest").GetString()));
    }

    [Theory]
    [InlineData("whole-by-fraction?a=3&b=3&c=4")]
    [InlineData("whole-by-fraction?a=5&b=1&c=9")]
    [InlineData("whole-by-fraction?a=3&b=2&c=4")]
    [InlineData("whole-by-fraction?a=1&b=3&c=4")]
    [InlineData("whole-by-fraction?a=2&b=5&c=4")]
    [InlineData("whole-by-fraction?a=2&b=3&c=4&d=1")]
    [InlineData("whole-by-fraction?a=2&b=3")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
