using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Going through one over the service (specs/037): questions, answers, steps, and visuals.</summary>
public sealed class UnitRateContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.unit-rate.rate-small"; // seed 268 asks 4 for 12 kr, then 6
    private const string Medium = "numbers.unit-rate.rate-medium"; // seed 3577 asks 5 for 35 kr, then 8
    private const string Large = "numbers.unit-rate.rate-large"; // seed 180 asks 6 for 90 kr, then 4; seed 1207 8 for 200 kr, then 3

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "268", "rate(4, 12, 6)", 4, 12, 6, 18)]
    [InlineData(Medium, "3577", "rate(5, 35, 8)", 5, 35, 8, 56)]
    [InlineData(Large, "180", "rate(6, 90, 4)", 6, 90, 4, 60)]
    [InlineData(Large, "1207", "rate(8, 200, 3)", 8, 200, 3, 75)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("unit-rate", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("75", "correct", "rate.correct")]
    [InlineData("25", "incorrect", "rate.unit")]
    [InlineData("600", "incorrect", "rate.times")]
    [InlineData("195", "incorrect", "rate.added")]
    [InlineData("74", "incorrect", "rate.generic")]
    [InlineData("75 kr", "correct", "rate.correct")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "1207" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_help_finds_the_price_of_one_and_names_the_answer_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/1207/steps/help/0");
        Assert.Equal(("rate-table", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal((8, 200, 3), (opening.GetProperty("visual").GetProperty("count").GetInt32(), opening.GetProperty("visual").GetProperty("price").GetInt32(), opening.GetProperty("visual").GetProperty("asked").GetInt32()));
        var one = await Get($"/api/instances/{Large}/1/1207/steps/help/1");
        Assert.Equal(25, one.GetProperty("visual").GetProperty("one").GetInt32());
        Assert.False(one.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/1207/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(75, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("unit-rate?a=3&b=12&c=5", 20)]
    [InlineData("unit-rate?a=4&b=36&c=7", 63)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("unit-rate?a=3&b=13&c=5")]
    [InlineData("unit-rate?a=3&b=12&c=3")]
    [InlineData("unit-rate?a=3&b=12")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
