using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Place value over the service (specs/027): questions, answers, steps, and visuals.</summary>
public sealed class PlaceValueContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Two = "numbers.place-value.place-two-digit"; // seed 206 asks the 7 in 73
    private const string Three = "numbers.place-value.place-three-digit"; // seed 250 asks the 5 in 582, seed 251 the 9 in 906
    private const string Four = "numbers.place-value.place-four-digit"; // seed 5214 asks the 6 in 1462

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Two, "206", "place(7, 73, 10)", 73, 10, 7, 70)]
    [InlineData(Three, "250", "place(5, 582, 100)", 582, 100, 5, 500)]
    [InlineData(Three, "251", "place(9, 906, 100)", 906, 100, 9, 900)]
    [InlineData(Four, "5214", "place(6, 1462, 10)", 1462, 10, 6, 60)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("place-value", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Four, "5214", "60", "correct", "place.correct")]
    [InlineData(Four, "5214", "6", "incorrect", "place.digit")]
    [InlineData(Four, "5214", "600", "incorrect", "place.shifted")]
    [InlineData(Four, "5214", "62", "incorrect", "place.tail")]
    [InlineData(Four, "5214", "1462", "incorrect", "place.generic")]
    [InlineData(Four, "5214", "x", "invalid-response", "invalid.notAnInteger")]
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
    public async Task The_help_writes_the_digits_and_names_the_answer_last()
    {
        var opening = await Get($"/api/instances/{Four}/1/5214/steps/help/0");
        Assert.Equal(("place-table", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(4, opening.GetProperty("visual").GetProperty("digits").GetArrayLength());
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Four}/1/5214/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(60, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("place-value?a=347&b=10", 3, 40)]
    [InlineData("place-value?a=1253&b=100", 4, 200)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int width, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(width, steps[0].GetProperty("visual").GetProperty("places").GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("place-value?a=307&b=10")] // the digit is 0
    [InlineData("place-value?a=344&b=10")] // 4 stands twice
    [InlineData("place-value?a=347&b=1000")]
    [InlineData("place-value?a=347")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
