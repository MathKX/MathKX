using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>Area and perimeter over the service (specs/018): questions, answers, steps, and visuals.</summary>
public sealed class ShapeContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Around = "geometry.perimeter.count-around"; // seed 3 draws 4 by 5
    private const string Perimeter = "geometry.perimeter.from-sides"; // seed 8 draws 13 cm by 5 cm
    private const string Squares = "geometry.area.count-squares"; // seed 9 draws 7 by 5
    private const string Area = "geometry.area.from-sides"; // seed 1 draws 5 cm by 7 cm
    private const string Split = "geometry.area-perimeter.l-area"; // seed 2 draws 7 by 5 without 2 by 1
    private const string Outline = "geometry.area-perimeter.l-perimeter"; // seed 6 draws 7 by 5 without 4 by 3

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Around, "3", "grid-perimeter", "2 · (4 + 5)", 4, 5, null, null, 18)]
    [InlineData(Perimeter, "8", "side-perimeter", "2 · (13 + 5)", 13, 5, null, null, 36)]
    [InlineData(Squares, "9", "grid-area", "7 · 5", 7, 5, null, null, 35)]
    [InlineData(Area, "1", "side-area", "5 · 7", 5, 7, null, null, 35)]
    [InlineData(Split, "2", "l-area", "7 · 5 − 2 · 1", 7, 5, 2, 1, 33)]
    [InlineData(Outline, "6", "l-perimeter", "2 · (7 + 5)", 7, 5, 4, 3, 24)]
    public async Task An_instance_names_its_form_and_its_answer_is_asked_for_separately(string definition, string seed, string form, string prompt, int a, int b, int? c, int? d, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal((form, prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32()));
        Assert.Equal(c, root.TryGetProperty("c", out var third) ? third.GetInt32() : null);
        Assert.Equal(d, root.TryGetProperty("d", out var fourth) ? fourth.GetInt32() : null);
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Perimeter, "8", "36 cm", "correct", "perimeter.correct")]
    [InlineData(Perimeter, "8", "36", "correct", "perimeter.correct")]
    [InlineData(Perimeter, "8", "65 cm", "incorrect", "perimeter.area")]
    [InlineData(Perimeter, "8", "36 cm²", "invalid-response", "invalid.notAnInteger")]
    [InlineData(Area, "1", "35 cm²", "correct", "area.correct")]
    [InlineData(Area, "1", "35cm2", "correct", "area.correct")]
    [InlineData(Area, "1", "24 cm^2", "incorrect", "area.perimeter")]
    [InlineData(Area, "1", "35 cm", "invalid-response", "invalid.notAnInteger")]
    [InlineData(Squares, "9", "35 cm²", "invalid-response", "invalid.notAnInteger")]
    [InlineData(Split, "2", "35", "incorrect", "split.whole")]
    [InlineData(Outline, "6", "23", "incorrect", "outline.area")]
    [InlineData(Outline, "6", "25", "incorrect", "outline.offByOne")]
    public async Task Only_an_answer_in_cm_may_have_its_unit(string definition, string seed, string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = definition, version = 1, seed }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((status, code), (result.RootElement.GetProperty("status").GetString(), result.RootElement.GetProperty("code").GetString()));
        Assert.Equal(status == "correct", result.RootElement.GetProperty("values").TryGetProperty("x", out _));
    }

    [Theory]
    [InlineData(Around, "3", "grid-rectangle", 3)]
    [InlineData(Perimeter, "8", "side-rectangle", 3)]
    [InlineData(Squares, "9", "grid-rectangle", 3)]
    [InlineData(Area, "1", "side-rectangle", 3)]
    [InlineData(Split, "2", "grid-l-shape", 4)]
    [InlineData(Outline, "6", "grid-l-shape", 3)]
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
    [InlineData("grid-perimeter?a=6&b=3", 18)]
    [InlineData("side-perimeter?a=9&b=4", 26)]
    [InlineData("grid-area?a=5&b=3", 15)]
    [InlineData("side-area?a=8&b=3", 24)]
    [InlineData("l-area?a=8&b=5&c=3&d=2", 34)]
    [InlineData("l-perimeter?a=8&b=5&c=3&d=2", 26)]
    public async Task A_lesson_visual_steps_to_its_own_answer(string query, int x)
    {
        var root = await Get($"/api/visuals/{query}");
        Assert.Equal(query.Contains("&d=", StringComparison.Ordinal), root.TryGetProperty("c", out _) && root.TryGetProperty("d", out _));
        Assert.Equal(x, root.GetProperty("steps").EnumerateArray().Last().GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task An_l_shape_gives_its_parts_and_sides_so_the_app_computes_nothing()
    {
        var area = (await Get("/api/visuals/l-area?a=8&b=5&c=3&d=2")).GetProperty("steps").EnumerateArray().Last().GetProperty("visual");
        Assert.Equal((24, 10), (area.GetProperty("bottom").GetInt32(), area.GetProperty("top").GetInt32()));

        var perimeter = (await Get("/api/visuals/l-perimeter?a=8&b=5&c=3&d=2")).GetProperty("steps").EnumerateArray().Last().GetProperty("visual");
        Assert.Equal([8, 3, 3, 2, 5, 5], perimeter.GetProperty("sides").EnumerateArray().Select(s => s.GetInt32()));
    }

    [Theory]
    [InlineData("perimeter-explorer")]
    [InlineData("area-explorer")]
    public async Task The_explorers_give_every_rectangle_with_its_perimeter_and_area(string type)
    {
        var root = await Get($"/api/visuals/{type}?width=4&height=3");
        Assert.Equal((type, 4, 3), (root.GetProperty("type").GetString(), root.GetProperty("width").GetInt32(), root.GetProperty("height").GetInt32()));
        var states = root.GetProperty("states").EnumerateArray().Select(s => (s.GetProperty("width").GetInt32(), s.GetProperty("height").GetInt32(), s.GetProperty("perimeter").GetInt32(), s.GetProperty("area").GetInt32())).ToList();
        Assert.Equal(100, states.Count);
        Assert.Contains((4, 3, 14, 12), states);
        Assert.Contains((10, 10, 40, 100), states);
    }

    [Theory]
    [InlineData("perimeter-explorer")]
    [InlineData("perimeter-explorer?width=4")]
    [InlineData("perimeter-explorer?width=11&height=3")]
    [InlineData("area-explorer?width=0&height=3")]
    [InlineData("grid-perimeter?a=11&b=3")]
    [InlineData("grid-area?a=5")]
    [InlineData("side-perimeter?a=21&b=3")]
    [InlineData("side-area?a=5&b=0")]
    [InlineData("l-area?a=8&b=5&c=3")]
    [InlineData("l-area?a=8&b=5&c=8&d=2")]
    [InlineData("l-perimeter?a=11&b=5&c=3&d=2")]
    [InlineData("l-perimeter?a=8&b=5&c=3&d=5")]
    public async Task Values_the_figures_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
