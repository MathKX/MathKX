using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Multiplying and dividing negative numbers over the service (specs/021): questions, answers, steps, and visuals.</summary>
public sealed class SignedContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Times = "numbers.integer-operations.times-a-negative"; // seed 40 asks 4 · (−7)
    private const string Both = "numbers.integer-operations.negative-times"; // seed 661 asks −6 · (−7)
    private const string Divide = "numbers.integer-operations.divide-negatives"; // seed 300 asks −36 : 4

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Times, "40", "signed-product", "4 · (−7)", 4, -7, -28)]
    [InlineData(Both, "661", "signed-product", "−6 · (−7)", -6, -7, 42)]
    [InlineData(Divide, "300", "signed-quotient", "−36 : 4", -36, 4, -9)]
    public async Task An_instance_names_its_form_and_its_answer_is_asked_for_separately(string definition, string seed, string form, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal((form, prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Times, "40", "-28", "correct", "negtimes.correct")]
    [InlineData(Times, "40", "−28", "correct", "negtimes.correct")]
    [InlineData(Times, "40", "28", "incorrect", "negtimes.sign")]
    [InlineData(Times, "40", "-3", "incorrect", "negtimes.added")]
    [InlineData(Both, "661", "-42", "incorrect", "negtimes.sign")]
    [InlineData(Divide, "300", "-9", "correct", "negdivide.correct")]
    [InlineData(Divide, "300", "9", "incorrect", "negdivide.sign")]
    [InlineData(Divide, "300", "-144", "incorrect", "negdivide.multiplied")]
    [InlineData(Divide, "300", "minus 9", "invalid-response", "invalid.notAnInteger")]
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
    [InlineData(Times, "40", "sign-pattern")]
    [InlineData(Both, "661", "sign-pattern")]
    [InlineData(Divide, "300", "sign-rule")]
    public async Task The_help_names_the_answer_in_the_last_step_only(string definition, string seed, string representation)
    {
        for (var index = 0; index < 3; index++)
        {
            var step = await Get($"/api/instances/{definition}/1/{seed}/steps/help/{index}");
            Assert.Equal((representation, 3), (step.GetProperty("representation").GetString(), step.GetProperty("count").GetInt32()));
            Assert.Equal(index == 2, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == 2, step.GetProperty("visual").TryGetProperty("x", out _));
        }
    }

    [Fact]
    public async Task A_lesson_pattern_gives_every_row_and_product_so_the_app_computes_nothing()
    {
        var last = (await Get("/api/visuals/signed-product?a=-2&b=-3")).GetProperty("steps").EnumerateArray().Last().GetProperty("visual");
        var rows = last.GetProperty("rows").EnumerateArray().Select(r => string.Join(",", r.EnumerateArray().Select(n => n.GetInt32()))).ToList();
        Assert.Equal(["2,-3,-6", "1,-3,-3", "0,-3,0", "-1,-3,3", "-2,-3,6"], rows);
        Assert.Equal(6, last.GetProperty("x").GetInt32());

        var rule = (await Get("/api/visuals/signed-quotient?a=20&b=-4")).GetProperty("steps")[1].GetProperty("visual");
        Assert.Equal(("negative", "negative"), (rule.GetProperty("answer").GetString(), rule.GetProperty("divisor").GetString()));
    }

    [Theory]
    [InlineData("signed-product?a=3&b=4")]
    [InlineData("signed-product?a=0&b=-4")]
    [InlineData("signed-product?a=-11&b=4")]
    [InlineData("signed-quotient?a=-13&b=3")]
    [InlineData("signed-quotient?a=-7&b=1")]
    [InlineData("signed-quotient?a=12&b=3")]
    public async Task Values_the_figures_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
