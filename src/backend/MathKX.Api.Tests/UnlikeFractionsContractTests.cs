using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Fractions with different denominators over the service (specs/022): questions, answers, steps, and visuals.</summary>
public sealed class UnlikeFractionsContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Half = "numbers.unlike-fractions.add-to-a-half"; // seed 2 asks 1/2 + 3/8
    private const string Add = "numbers.unlike-fractions.add"; // seed 10 asks 1/3 + 1/4
    private const string Subtract = "numbers.unlike-fractions.subtract"; // seed 29 asks 5/6 − 1/4

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Half, "2", "unlike-fraction-sum", "1/2 + 3/8", 1, 2, 3, 8, 7, 8)]
    [InlineData(Add, "10", "unlike-fraction-sum", "1/3 + 1/4", 1, 3, 1, 4, 7, 12)]
    [InlineData(Subtract, "29", "unlike-fraction-difference", "5/6 − 1/4", 5, 6, 1, 4, 7, 12)]
    public async Task An_instance_carries_both_fractions_and_its_answer_is_asked_for_separately(string definition, string seed, string form, string prompt, int a, int b, int c, int d, int top, int bottom)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal((form, prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c, d), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32(), root.GetProperty("d").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("fraction", top, bottom), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    [Theory]
    [InlineData(Add, "10", "7/12", "correct", "usum.correct")]
    [InlineData(Add, "10", "14 / 24", "correct", "usum.correct")]
    [InlineData(Add, "10", "2/7", "incorrect", "usum.parts")]
    [InlineData(Add, "10", "2/12", "incorrect", "usum.numerators")]
    [InlineData(Add, "10", "1", "incorrect", "usum.count")]
    [InlineData(Subtract, "29", "7/12", "correct", "udiff.correct")]
    [InlineData(Subtract, "29", "4/2", "incorrect", "udiff.parts")]
    [InlineData(Subtract, "29", "4/6", "incorrect", "udiff.numerators")]
    [InlineData(Subtract, "29", "7/0", "invalid-response", "invalid.zeroDenominator")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "fraction", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData(Half, "2")]
    [InlineData(Subtract, "29")]
    public async Task The_help_names_the_answer_in_the_last_step_only(string definition, string seed)
    {
        for (var index = 0; index < 3; index++)
        {
            var step = await Get($"/api/instances/{definition}/1/{seed}/steps/help/{index}");
            Assert.Equal(("common-parts", 3), (step.GetProperty("representation").GetString(), step.GetProperty("count").GetInt32()));
            Assert.Equal(index == 2, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == 2, step.GetProperty("visual").TryGetProperty("x", out _));
        }
    }

    [Fact]
    public async Task A_lesson_visual_gives_both_bars_cut_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/unlike-fraction-sum?a=1&b=2&c=1&d=3")).GetProperty("steps");
        var cut = steps[1].GetProperty("visual");
        Assert.Equal((6, 3, 6, 2), (cut.GetProperty("firstParts").GetInt32(), cut.GetProperty("firstColoured").GetInt32(), cut.GetProperty("secondParts").GetInt32(), cut.GetProperty("secondColoured").GetInt32()));
        Assert.Equal("5/6", steps[2].GetProperty("visual").GetProperty("x").GetString());
    }

    [Theory]
    [InlineData("unlike-fraction-sum?a=1&b=2&c=1&d=2")]
    [InlineData("unlike-fraction-sum?a=1&b=4&c=1&d=5")]
    [InlineData("unlike-fraction-sum?a=3&b=4&c=1&d=2")]
    [InlineData("unlike-fraction-difference?a=1&b=3&c=1&d=2")]
    [InlineData("unlike-fraction-sum?a=1&b=2&c=1")]
    [InlineData("unlike-fraction-sum?a=1&b=2&c=2&d=4")]
    public async Task Values_the_bars_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
