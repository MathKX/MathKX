using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Common factors and multiples over the service (specs/025): questions, answers, steps, and visuals.</summary>
public sealed class CommonFactorsContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Multiple = "numbers.factors-and-multiples.common-multiple"; // seed 208 asks lcm(6, 9)
    private const string Factor = "numbers.factors-and-multiples.common-factor"; // seed 41 asks gcd(16, 24)
    private const string FactorTo60 = "numbers.factors-and-multiples.common-factor-to-60"; // seed 671 asks gcd(18, 45)

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Multiple, "208", "common-multiple", "lcm(6, 9)", 6, 9, 18)]
    [InlineData(Factor, "41", "common-factor", "gcd(16, 24)", 16, 24, 8)]
    [InlineData(FactorTo60, "671", "common-factor", "gcd(18, 45)", 18, 45, 9)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string form, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal((form, prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Multiple, "208", "18", "correct", "lcm.correct")]
    [InlineData(Multiple, "208", "54", "incorrect", "lcm.product")]
    [InlineData(Multiple, "208", "3", "incorrect", "lcm.factor")]
    [InlineData(Multiple, "208", "36", "incorrect", "lcm.notLeast")]
    [InlineData(Factor, "41", "8", "correct", "gcd.correct")]
    [InlineData(Factor, "41", "48", "incorrect", "gcd.multiple")]
    [InlineData(Factor, "41", "4", "incorrect", "gcd.notLargest")]
    [InlineData(Factor, "41", "x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData(Multiple, "208", 9)]
    [InlineData(Factor, "41", 5)]
    public async Task The_help_lists_each_number_and_names_the_answer_last(string definition, string seed, int first)
    {
        var opening = await Get($"/api/instances/{definition}/1/{seed}/steps/help/0");
        Assert.Equal(("common-lists", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(first, opening.GetProperty("visual").GetProperty("lists")[0].GetArrayLength());
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{definition}/1/{seed}/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.True(closing.GetProperty("visual").TryGetProperty("common", out _));
    }

    [Theory]
    [InlineData("common-multiple?a=4&b=6", 6, 12)]
    [InlineData("common-factor?a=12&b=18", 6, 6)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int listed, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(listed, steps[0].GetProperty("visual").GetProperty("lists")[0].GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("common-factor?a=3&b=4")] // only 1 in common
    [InlineData("common-factor?a=18&b=12")] // a < b
    [InlineData("common-multiple?a=4&b=13")]
    [InlineData("common-multiple?a=4")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
