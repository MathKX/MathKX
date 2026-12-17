using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Fractions over the service (specs/016): questions, an answer that is a fraction, steps, and visuals.</summary>
public sealed class FractionContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Bar = "numbers.fractions.read-a-bar"; // seed 1 draws 3/4
    private const string MoreParts = "numbers.equal-fractions.more-parts"; // seed 17 draws 2/3 = ?/6
    private const string Add = "numbers.adding-fractions.add"; // seed 9 draws 2/7 + 3/7

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    private async Task<HttpResponseMessage> Validate(string definition, string seed, string kind, string text)
    {
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind, originalText = text } });
    }

    [Theory]
    [InlineData(Bar, "1", "fraction-part", "?/?", 3, 4, null)]
    [InlineData(MoreParts, "17", "equal-fraction", "2/3 = ?/6", 2, 3, 6)]
    [InlineData(Add, "9", "fraction-sum", "2/7 + 3/7", 2, 3, 7)]
    public async Task An_instance_names_its_form_and_never_its_answer(string definition, string seed, string form, string prompt, int a, int b, int? c)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(form, root.GetProperty("form").GetString());
        Assert.Equal(prompt, root.GetProperty("prompt").GetString());
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.Equal(c, root.TryGetProperty("c", out var third) ? third.GetInt32() : null);
        Assert.False(root.TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData("3/4", "correct", "part.correct")]
    [InlineData("6/8", "correct", "part.correct")]
    [InlineData("4/3", "incorrect", "part.flipped")]
    [InlineData("3", "incorrect", "part.count")]
    [InlineData("3/0", "invalid-response", "invalid.zeroDenominator")]
    [InlineData("tre", "invalid-response", "invalid.notAFraction")]
    public async Task A_fraction_is_judged_and_only_a_correct_result_carries_the_answer(string text, string status, string code)
    {
        var response = await Validate(Bar, "1", "fraction", text);
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(status, result.RootElement.GetProperty("status").GetString());
        Assert.Equal(code, result.RootElement.GetProperty("code").GetString());
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData(Bar, "1", "integer")]
    [InlineData(MoreParts, "17", "fraction")]
    public async Task An_answer_of_another_kind_than_the_question_asks_for_is_refused(string definition, string seed, string kind)
    {
        var response = await Validate(definition, seed, kind, "3");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("invalid-artifact", problem.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_answer_of_a_fraction_question_has_both_numbers()
    {
        var sum = (await Get($"/api/instances/{Add}/1/9/answer")).GetProperty("answer");
        Assert.Equal(("fraction", 5, 7), (sum.GetProperty("kind").GetString(), sum.GetProperty("value").GetInt32(), sum.GetProperty("denominator").GetInt32()));

        var whole = (await Get($"/api/instances/{MoreParts}/1/17/answer")).GetProperty("answer");
        Assert.Equal(("integer", 4), (whole.GetProperty("kind").GetString(), whole.GetProperty("value").GetInt32()));
        Assert.False(whole.TryGetProperty("denominator", out _));
    }

    [Theory]
    [InlineData(Bar, "1", "fraction-bar")]
    [InlineData(MoreParts, "17", "fraction-cut")]
    [InlineData(Add, "9", "fraction-parts")]
    public async Task The_help_names_the_answer_in_the_last_step_only(string definition, string seed, string representation)
    {
        for (var index = 0; index < 3; index++)
        {
            var step = await Get($"/api/instances/{definition}/1/{seed}/steps/help/{index}");
            Assert.Equal(representation, step.GetProperty("representation").GetString());
            Assert.Equal(3, step.GetProperty("count").GetInt32());
            Assert.Equal(index == 2, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == 2, step.GetProperty("visual").TryGetProperty("x", out _));
        }
    }

    [Theory]
    [InlineData("equal-fraction", 2, 3, 12, "8/12")]
    [InlineData("fraction-sum", 2, 1, 5, "3/5")]
    [InlineData("fraction-difference", 5, 2, 8, "3/8")]
    public async Task A_lesson_visual_steps_to_its_own_answer(string type, int a, int b, int c, string x)
    {
        var root = await Get($"/api/visuals/{type}?a={a}&b={b}&c={c}");
        Assert.Equal(c, root.GetProperty("c").GetInt32());
        Assert.Equal(x, root.GetProperty("steps").EnumerateArray().Last().GetProperty("visual").GetProperty("x").GetString());
    }

    [Fact]
    public async Task The_explorers_say_what_they_can_draw()
    {
        var fraction = await Get("/api/visuals/fraction-explorer?parts=4");
        Assert.Equal((4, 2, 12), (fraction.GetProperty("parts").GetInt32(), fraction.GetProperty("min").GetInt32(), fraction.GetProperty("max").GetInt32()));

        var states = (await Get("/api/visuals/equal-fractions-explorer?a=1&b=2")).GetProperty("states").EnumerateArray().ToList();
        Assert.Equal([(1, 1, 2), (2, 2, 4), (3, 3, 6), (4, 4, 8), (5, 5, 10), (6, 6, 12)], states.Select(s => (s.GetProperty("pieces").GetInt32(), s.GetProperty("numerator").GetInt32(), s.GetProperty("denominator").GetInt32())));
    }

    [Theory]
    [InlineData("fraction-explorer")]
    [InlineData("fraction-explorer?parts=13")]
    [InlineData("equal-fractions-explorer?a=2&b=2")]
    [InlineData("equal-fractions-explorer?a=1&b=7")]
    [InlineData("equal-fraction?a=1&b=2")]
    [InlineData("equal-fraction?a=1&b=4&c=6")]
    [InlineData("fraction-sum?a=3&b=3&c=5")]
    [InlineData("fraction-difference?a=2&b=2&c=5")]
    public async Task Values_the_figures_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
