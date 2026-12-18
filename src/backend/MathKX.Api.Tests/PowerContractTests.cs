using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Powers, square roots, and Pythagoras over the service (specs/019): questions, answers, steps, and visuals.</summary>
public sealed class PowerContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Square = "numbers.powers.square-numbers"; // seed 1 asks 7^2
    private const string Power = "numbers.powers.powers"; // seed 13 asks 3^4
    private const string Root = "numbers.square-roots.of-square-numbers"; // seed 7 asks √25
    private const string Hypotenuse = "geometry.pythagorean-theorem.hypotenuse"; // seed 2 draws legs of 8 cm and 15 cm
    private const string Leg = "geometry.pythagorean-theorem.leg"; // seed 4 draws a leg of 12 cm and a hypotenuse of 15 cm

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Square, "1", "square-number", "7^2", 7, 2, 49)]
    [InlineData(Power, "13", "power", "3^4", 3, 4, 81)]
    [InlineData(Root, "7", "square-root", "√25", 25, 2, 5)]
    [InlineData(Hypotenuse, "2", "hypotenuse", "√(8² + 15²)", 8, 15, 17)]
    [InlineData(Leg, "4", "leg", "√(15² − 12²)", 12, 15, 9)]
    public async Task An_instance_names_its_form_and_its_answer_is_asked_for_separately(string definition, string seed, string form, string prompt, int a, int b, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal((form, prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.False(root.TryGetProperty("c", out _));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Hypotenuse, "2", "17 cm", "correct", "hypotenuse.correct")]
    [InlineData(Hypotenuse, "2", "17", "correct", "hypotenuse.correct")]
    [InlineData(Hypotenuse, "2", "289 cm", "incorrect", "hypotenuse.squares")]
    [InlineData(Hypotenuse, "2", "23", "incorrect", "hypotenuse.added")]
    [InlineData(Hypotenuse, "2", "17 cm²", "invalid-response", "invalid.notAnInteger")]
    [InlineData(Leg, "4", "9cm", "correct", "leg.correct")]
    [InlineData(Leg, "4", "3", "incorrect", "leg.subtracted")]
    [InlineData(Power, "13", "81 cm", "invalid-response", "invalid.notAnInteger")]
    [InlineData(Power, "13", "12", "incorrect", "power.multiplied")]
    [InlineData(Root, "7", "25", "incorrect", "root.same")]
    [InlineData(Square, "1", "14", "incorrect", "square.doubled")]
    public async Task Only_a_side_may_have_its_unit(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData(Square, "1", "grid-square", 3)]
    [InlineData(Power, "13", "repeated-factors", 4)]
    [InlineData(Root, "7", "grid-square", 3)]
    [InlineData(Hypotenuse, "2", "right-triangle", 4)]
    [InlineData(Leg, "4", "right-triangle", 4)]
    public async Task The_help_names_the_answer_in_the_last_step_only(string definition, string seed, string representation, int count)
    {
        for (var index = 0; index < count; index++)
        {
            var step = await Get($"/api/instances/{definition}/1/{seed}/steps/help/{index}");
            Assert.Equal((representation, count), (step.GetProperty("representation").GetString(), step.GetProperty("count").GetInt32()));
            Assert.Equal(index == count - 1, step.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == count - 1, step.GetProperty("visual").TryGetProperty("x", out _));
        }
    }

    [Theory]
    [InlineData("square-number?a=5&b=2", 25)]
    [InlineData("power?a=2&b=5", 32)]
    [InlineData("square-root?a=64&b=2", 8)]
    [InlineData("hypotenuse?a=3&b=4", 5)]
    [InlineData("leg?a=5&b=13", 12)]
    public async Task A_lesson_visual_steps_to_its_own_answer(string query, int x)
    {
        var root = await Get($"/api/visuals/{query}");
        Assert.Equal(x, root.GetProperty("steps").EnumerateArray().Last().GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task A_power_and_a_triangle_give_every_product_and_square_so_the_app_computes_nothing()
    {
        var factors = (await Get("/api/visuals/power?a=2&b=5")).GetProperty("steps").EnumerateArray()
            .Select(s => s.GetProperty("visual").GetProperty("factors").EnumerateArray().Select(f => f.GetInt64()).ToArray()).ToList();
        Assert.Equal([[2L, 2, 2, 2, 2], [4L, 2, 2, 2], [8L, 2, 2], [16L, 2], [32L]], factors);

        var sum = (await Get("/api/visuals/hypotenuse?a=3&b=4")).GetProperty("steps")[2].GetProperty("visual");
        Assert.Equal((9, 16, 25), (sum.GetProperty("acrossSquare").GetInt32(), sum.GetProperty("upSquare").GetInt32(), sum.GetProperty("longSquare").GetInt32()));
    }

    [Fact]
    public async Task The_explorer_gives_every_square_with_its_area()
    {
        var root = await Get("/api/visuals/square-explorer?side=3");
        Assert.Equal(("square-explorer", 3), (root.GetProperty("type").GetString(), root.GetProperty("side").GetInt32()));
        var states = root.GetProperty("states").EnumerateArray().Select(s => (s.GetProperty("side").GetInt32(), s.GetProperty("square").GetInt32())).ToList();
        Assert.Equal(Enumerable.Range(1, 10).Select(s => (s, s * s)), states);
    }

    [Theory]
    [InlineData("square-explorer")]
    [InlineData("square-explorer?side=0")]
    [InlineData("square-explorer?side=11")]
    [InlineData("square-number?a=11&b=2")]
    [InlineData("square-number?a=5&b=3")]
    [InlineData("power?a=4&b=5")]
    [InlineData("power?a=2")]
    [InlineData("square-root?a=50&b=2")]
    [InlineData("hypotenuse?a=3&b=5")]
    [InlineData("leg?a=13&b=5")]
    public async Task Values_the_figures_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
