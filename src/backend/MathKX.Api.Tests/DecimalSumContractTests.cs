using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>A decimal plus a decimal over the service (specs/061): questions, answers, steps, and visuals.</summary>
public sealed class DecimalSumContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "numbers.adding-decimals.decimal-sum-small"; // seed 1 asks 0.4 + 0.6, seed 5 asks 0.2 + 0.9
    private const string Medium = "numbers.adding-decimals.decimal-sum-medium"; // seed 2 asks 0.6 + 0.45
    private const string Large = "numbers.adding-decimals.decimal-sum-large"; // seed 4 asks 1.93 + 1.5

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "1", "0.4 + 0.6", 40, 60)]
    [InlineData(Small, "5", "0.2 + 0.9", 20, 90)]
    [InlineData(Medium, "2", "0.6 + 0.45", 60, 45)]
    [InlineData(Large, "4", "1.93 + 1.5", 193, 150)]
    public async Task An_instance_carries_hundredths_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("decimal-sum", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("decimal", a + b, 100), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32(), answer.GetProperty("denominator").GetInt32()));
    }

    private async Task<HttpResponseMessage> Submit(string kind, string text)
    {
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "2" }, artifact = new { kind, originalText = text } });
    }

    [Theory]
    [InlineData("1,05", "correct", "decsum.correct")]
    [InlineData("1.050", "correct", "decsum.correct")]
    [InlineData("0,51", "incorrect", "decsum.lined")]
    [InlineData("0,05", "incorrect", "decsum.carry")]
    [InlineData("10,5", "incorrect", "decsum.point")]
    [InlineData("2", "incorrect", "decsum.generic")]
    [InlineData("en", "invalid-response", "invalid.notADecimal")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var response = await Submit("decimal", text);
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData("integer")]
    [InlineData("fraction")]
    public async Task An_answer_of_another_kind_is_refused(string kind)
    {
        using var response = await Submit(kind, "1");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_help_fills_the_empty_place_and_names_the_sum_last()
    {
        static string Row(JsonElement digits) => string.Join(' ', digits.EnumerateArray().Select(d => d.ValueKind == JsonValueKind.Null ? "-" : $"{d.GetInt32()}"));
        var opening = await Get($"/api/instances/{Medium}/1/2/steps/help/0");
        Assert.Equal(("decimal-columns", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(("0 6 -", "0 4 5"), (Row(opening.GetProperty("visual").GetProperty("first")), Row(opening.GetProperty("visual").GetProperty("second"))));
        var filled = (await Get($"/api/instances/{Medium}/1/2/steps/help/1")).GetProperty("visual");
        Assert.Equal("0 6 0", Row(filled.GetProperty("first")));
        Assert.False(filled.TryGetProperty("x", out _) || filled.TryGetProperty("sum", out _) || filled.TryGetProperty("carried", out _));
        var closing = await Get($"/api/instances/{Medium}/1/2/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        var solved = closing.GetProperty("visual");
        Assert.Equal(("1 0 0", "1 0 5", "1.05"), (Row(solved.GetProperty("carried")), Row(solved.GetProperty("sum")), solved.GetProperty("x").GetString()));
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/decimal-sum?a=70&b=30")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(("1.0", "1"), (steps[2].GetProperty("visual").GetProperty("x").GetString(), steps[2].GetProperty("visual").GetProperty("shorter").GetString()));
    }

    [Theory]
    [InlineData("decimal-sum?a=100&b=25")]
    [InlineData("decimal-sum?a=550&b=450")]
    [InlineData("decimal-sum?a=30&b=25&c=1")]
    [InlineData("decimal-sum?a=0.3&b=0.25")]
    [InlineData("decimal-sum?a=30")]
    public async Task Numbers_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
