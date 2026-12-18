using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Rounding over the service (specs/026): questions, answers, steps, and visuals.</summary>
public sealed class RoundingContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string TenSmall = "numbers.rounding.round-to-ten-small"; // seed 40 asks round(68, 10)
    private const string Ten = "numbers.rounding.round-to-ten"; // seed 995 asks round(452, 10)
    private const string Hundred = "numbers.rounding.round-to-hundred"; // seed 343 asks round(749, 100), seed 401 round(650, 100)

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(TenSmall, "40", "round(68, 10)", 68, 10, 70)]
    [InlineData(Ten, "995", "round(452, 10)", 452, 10, 450)]
    [InlineData(Hundred, "343", "round(749, 100)", 749, 100, 700)]
    [InlineData(Hundred, "401", "round(650, 100)", 650, 100, 700)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("round", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Hundred, "343", "700", "correct", "round.correct")]
    [InlineData(Hundred, "343", "800", "incorrect", "round.chained")] // 749 to 750 to 800
    [InlineData(Hundred, "343", "750", "incorrect", "round.place")]
    [InlineData(Hundred, "401", "600", "incorrect", "round.half")]
    [InlineData(Ten, "995", "460", "incorrect", "round.wrongWay")]
    [InlineData(Ten, "995", "452", "incorrect", "round.generic")]
    [InlineData(Ten, "995", "x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_draws_the_neighbours_and_names_the_answer_last()
    {
        var opening = await Get($"/api/instances/{Hundred}/1/343/steps/help/0");
        Assert.Equal(("rounding-line", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal((700, 800), (opening.GetProperty("visual").GetProperty("lower").GetInt32(), opening.GetProperty("visual").GetProperty("upper").GetInt32()));
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Hundred}/1/343/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(700, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("round?a=347&b=10", 340, 350)]
    [InlineData("round?a=347&b=100", 300, 300)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int lower, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(lower, steps[0].GetProperty("visual").GetProperty("lower").GetInt32());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("round?a=340&b=10")] // nothing to round
    [InlineData("round?a=347&b=1000")]
    [InlineData("round?a=1347&b=10")]
    [InlineData("round?a=347")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
