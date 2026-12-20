using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Putting a number in an expression over the service (specs/051): questions, answers, steps, and visuals.</summary>
public sealed class SubstitutionContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "algebra.substitution.substitute-small"; // seed 244 asks 4x + 7 when x = 3
    private const string Medium = "algebra.substitution.substitute-medium"; // seed 505 asks 6x + 9 when x = 7
    private const string Large = "algebra.substitution.substitute-large"; // seed 1118 asks 8x + 25 when x = 6; seed 3186 9x + 40 when x = 10

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "244", "substitute(4, 7, 3)", 4, 7, 3, 19)]
    [InlineData(Medium, "505", "substitute(6, 9, 7)", 6, 9, 7, 51)]
    [InlineData(Large, "1118", "substitute(8, 25, 6)", 8, 25, 6, 73)]
    [InlineData(Large, "3186", "substitute(9, 40, 10)", 9, 40, 10, 130)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("substitution", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("73", "correct", "subst.correct")]
    [InlineData("111", "incorrect", "subst.joined")] // 86 + 25
    [InlineData("86", "incorrect", "subst.joined")]
    [InlineData("39", "incorrect", "subst.added")]
    [InlineData("48", "incorrect", "subst.product")]
    [InlineData("72", "incorrect", "subst.generic")]
    [InlineData("73 cm²", "invalid-response", "invalid.notAnInteger")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "1118" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_swaps_x_multiplies_and_names_the_value_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/1118/steps/help/0");
        Assert.Equal(("substitute-steps", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((8, 25, 6), (visual.GetProperty("coefficient").GetInt32(), visual.GetProperty("constant").GetInt32(), visual.GetProperty("value").GetInt32()));
        Assert.False(visual.TryGetProperty("x", out _));
        var times = (await Get($"/api/instances/{Large}/1/1118/steps/help/1")).GetProperty("visual");
        Assert.Equal(48, times.GetProperty("product").GetInt32());
        Assert.False(times.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/1118/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(73, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("substitution?a=3&b=2&c=4", 14)]
    [InlineData("substitution?a=5&b=1&c=3", 16)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("substitution?a=1&b=2&c=4")]
    [InlineData("substitution?a=3&b=0&c=4")]
    [InlineData("substitution?a=3&b=51&c=4")]
    [InlineData("substitution?a=3&b=2&c=11")]
    [InlineData("substitution?a=3&b=2")]
    [InlineData("substitution?a=3&b=2&c=4&d=1")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
