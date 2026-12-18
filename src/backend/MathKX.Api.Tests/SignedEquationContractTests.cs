using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Equations with negative numbers over the service (specs/023): questions, answers, steps, and visuals.</summary>
public sealed class SignedEquationContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Sum = "algebra.linear-equations.undo-a-sum"; // seed 42 asks x − 6 = −2
    private const string Product = "algebra.linear-equations.undo-a-product"; // seed 420 asks −6x = 42
    private const string TwoSteps = "algebra.linear-equations.two-steps"; // seed 1333 asks 3x + 8 = −7

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Sum, "42", "x − 6 = −2", 1, -2, -6, 4)]
    [InlineData(Product, "420", "−6x = 42", -6, 42, 0, -7)]
    [InlineData(TwoSteps, "1333", "3x + 8 = −7", 3, -7, 8, -5)]
    public async Task An_instance_carries_the_equation_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("signed-equation", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Sum, "42", "4", "correct", "lineq.correct")]
    [InlineData(Sum, "42", "−4", "incorrect", "lineq.sign")]
    [InlineData(Sum, "42", "-8", "incorrect", "lineq.addend")]
    [InlineData(Product, "420", "-252", "incorrect", "lineq.multiplied")]
    [InlineData(TwoSteps, "1333", "-5", "correct", "lineq.correct")]
    [InlineData(TwoSteps, "1333", "-45", "incorrect", "lineq.multiplied")]
    [InlineData(TwoSteps, "1333", "1", "incorrect", "lineq.generic")]
    [InlineData(TwoSteps, "1333", "x", "invalid-response", "invalid.notAnInteger")]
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
    [InlineData(Sum, "42", 2)]
    [InlineData(Product, "420", 2)]
    [InlineData(TwoSteps, "1333", 3)]
    public async Task The_help_names_the_answer_in_the_last_step_only(string definition, string seed, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var step = await Get($"/api/instances/{definition}/1/{seed}/steps/help/{index}");
            Assert.Equal(("inverse-steps", count), (step.GetProperty("representation").GetString(), step.GetProperty("count").GetInt32()));
            Assert.Equal(index == count - 1, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == count - 1, step.GetProperty("visual").TryGetProperty("x", out _));
        }
    }

    [Fact]
    public async Task A_lesson_visual_gives_every_line_so_the_app_computes_nothing()
    {
        var steps = (await Get("/api/visuals/signed-equation?a=2&b=-11&c=-5")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        var rows = steps[2].GetProperty("visual").GetProperty("rows");
        Assert.Equal("[[2,-5,-11],[2,0,-6],[1,0,-3]]", rows.GetRawText().Replace(" ", "", StringComparison.Ordinal));
        Assert.Equal(-3, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("signed-equation?a=2&b=11&c=3")] // only positive numbers
    [InlineData("signed-equation?a=2&b=-4&c=1")] // not whole
    [InlineData("signed-equation?a=1&b=-4&c=0")] // nothing to undo
    [InlineData("signed-equation?a=2&b=-11")]
    [InlineData("signed-equation?a=2&b=-11&c=-21")]
    public async Task Equations_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
