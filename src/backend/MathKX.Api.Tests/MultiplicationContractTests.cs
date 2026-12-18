using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Multiplication and division over the service (specs/020): questions, answers, steps, and visuals.</summary>
public sealed class MultiplicationContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Groups = "numbers.multiplication.equal-groups"; // seed 7 draws 3 groups of 5
    private const string Tables = "numbers.multiplication-tables.times-tables"; // seed 69 asks 7 · 8
    private const string Divide = "numbers.division.divide-small"; // seed 90 asks 15 : 3

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Groups, "7", "groups-of", "3 · 5", 3, 5, 15)]
    [InlineData(Tables, "69", "times", "7 · 8", 7, 8, 56)]
    [InlineData(Divide, "90", "quotient", "15 : 3", 15, 3, 5)]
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
    [InlineData(Groups, "7", "15", "correct", "groups.correct")]
    [InlineData(Groups, "7", "8", "incorrect", "groups.added")]
    [InlineData(Groups, "7", "3", "incorrect", "groups.count")]
    [InlineData(Tables, "69", "56", "correct", "times.correct")]
    [InlineData(Tables, "69", "48", "incorrect", "times.row")]
    [InlineData(Tables, "69", "56 cm", "invalid-response", "invalid.notAnInteger")]
    [InlineData(Divide, "90", "5", "correct", "quotient.correct")]
    [InlineData(Divide, "90", "45", "incorrect", "quotient.multiplied")]
    [InlineData(Divide, "90", "3", "incorrect", "quotient.divisor")]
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
    [InlineData(Groups, "7", "equal-groups")]
    [InlineData(Tables, "69", "times-array")]
    [InlineData(Divide, "90", "division-array")]
    public async Task The_help_names_the_answer_and_the_totals_in_the_last_step_only(string definition, string seed, string representation)
    {
        for (var index = 0; index < 3; index++)
        {
            var step = await Get($"/api/instances/{definition}/1/{seed}/steps/help/{index}");
            Assert.Equal((representation, 3), (step.GetProperty("representation").GetString(), step.GetProperty("count").GetInt32()));
            Assert.Equal(index == 2, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == 2, step.GetProperty("visual").TryGetProperty("x", out _));
            Assert.Equal(index == 2, step.GetProperty("visual").TryGetProperty("totals", out _));
        }
    }

    [Theory]
    [InlineData("groups-of?a=4&b=3", 12, "3,6,9,12")]
    [InlineData("times?a=6&b=7", 42, "7,14,21,28,35,42")]
    [InlineData("quotient?a=12&b=3", 4, "3,6,9,12")]
    public async Task A_lesson_visual_steps_to_its_own_answer_with_every_total(string query, int x, string totals)
    {
        var last = (await Get($"/api/visuals/{query}")).GetProperty("steps").EnumerateArray().Last().GetProperty("visual");
        Assert.Equal(x, last.GetProperty("x").GetInt32());
        Assert.Equal(totals, string.Join(",", last.GetProperty("totals").EnumerateArray().Select(t => t.GetInt32())));
    }

    [Fact]
    public async Task The_times_explorer_gives_every_product()
    {
        var root = await Get("/api/visuals/times-explorer?width=3&height=4");
        Assert.Equal(("times-explorer", 3, 4), (root.GetProperty("type").GetString(), root.GetProperty("width").GetInt32(), root.GetProperty("height").GetInt32()));
        Assert.Contains(root.GetProperty("states").EnumerateArray(), s => s.GetProperty("width").GetInt32() == 8 && s.GetProperty("height").GetInt32() == 7 && s.GetProperty("area").GetInt32() == 56);
    }

    [Theory]
    [InlineData("times-explorer?width=11&height=4")]
    [InlineData("groups-of?a=6&b=3")]
    [InlineData("groups-of?a=4&b=7")]
    [InlineData("times?a=11&b=3")]
    [InlineData("quotient?a=13&b=3")]
    [InlineData("quotient?a=7&b=1")]
    public async Task Values_the_figures_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
