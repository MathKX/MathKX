using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The area of a trapezoid over the service (specs/050): questions, answers, steps, and visuals.</summary>
public sealed class TrapezoidAreaContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.trapezoid-area.trapezoid-small"; // seed 103 asks 4 and 2 with a height of 3
    private const string Medium = "geometry.trapezoid-area.trapezoid-medium"; // seed 1098 asks 9 and 5, height 6
    private const string Large = "geometry.trapezoid-area.trapezoid-large"; // seed 52 asks 11 and 7, height 8; seed 696 12 and 5, height 6

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "103", "trapezoid(4, 2, 3)", 4, 2, 3, 9)]
    [InlineData(Medium, "1098", "trapezoid(9, 5, 6)", 9, 5, 6, 42)]
    [InlineData(Large, "52", "trapezoid(11, 7, 8)", 11, 7, 8, 72)]
    [InlineData(Large, "696", "trapezoid(12, 5, 6)", 12, 5, 6, 51)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("trapezoid-area", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData("51", "correct", "trap.correct")]
    [InlineData("102", "incorrect", "trap.whole")]
    [InlineData("72", "incorrect", "trap.side")]
    [InlineData("30", "incorrect", "trap.side")]
    [InlineData("50", "incorrect", "trap.generic")]
    [InlineData("51 cm²", "correct", "trap.correct")]
    [InlineData("51 cm³", "invalid-response", "invalid.notAnInteger")]
    [InlineData("x", "invalid-response", "invalid.notAnInteger")]
    public async Task A_wrong_answer_gets_its_code_and_only_a_correct_one_the_answer(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "696" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Fact]
    public async Task The_sides_mean_without_the_height_has_its_code()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "52" }, artifact = new { kind = "integer", originalText = "9" } });
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("trap.height", result.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_help_adds_a_copy_gives_the_parallelogram_and_names_the_area_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/696/steps/help/0");
        Assert.Equal(("trapezoid-double", 4, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        var visual = opening.GetProperty("visual");
        Assert.Equal((12, 5, 6, 3), (visual.GetProperty("bottom").GetInt32(), visual.GetProperty("top").GetInt32(), visual.GetProperty("height").GetInt32(), visual.GetProperty("shift").GetInt32()));
        Assert.False(visual.TryGetProperty("x", out _));
        var copy = (await Get($"/api/instances/{Large}/1/696/steps/help/1")).GetProperty("visual");
        Assert.Equal(("copy", 17), (copy.GetProperty("mark").GetString(), copy.GetProperty("sum").GetInt32()));
        var whole = (await Get($"/api/instances/{Large}/1/696/steps/help/2")).GetProperty("visual");
        Assert.Equal(102, whole.GetProperty("whole").GetInt32());
        Assert.False(whole.TryGetProperty("x", out _));
        var closing = await Get($"/api/instances/{Large}/1/696/steps/help/3");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(51, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("trapezoid-area?a=6&b=2&c=4", 16)]
    [InlineData("trapezoid-area?a=7&b=3&c=4", 20)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(4, steps.GetArrayLength());
        Assert.Equal(x, steps[3].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("trapezoid-area?a=5&b=2&c=3")] // half a square centimetre
    [InlineData("trapezoid-area?a=4&b=6&c=2")] // the top longer than the bottom
    [InlineData("trapezoid-area?a=4&b=2&c=2")] // the area is the two sides added
    [InlineData("trapezoid-area?a=13&b=3&c=2")]
    [InlineData("trapezoid-area?a=6&b=2")]
    [InlineData("trapezoid-area?a=6&b=2&c=4&d=1")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
