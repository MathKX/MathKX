using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MathKX.Api.Tests;

/// <summary>The volume of a box over the service (specs/034): questions, answers, steps, and visuals.</summary>
public sealed class CuboidContractTests(GuestApiFactory factory) : IClassFixture<GuestApiFactory>
{
    private const string Small = "geometry.cuboid-volume.cuboid-small"; // seed 7 asks 2 by 4 by 4
    private const string Medium = "geometry.cuboid-volume.cuboid-medium"; // seed 195 asks 3 by 5 by 4
    private const string Large = "geometry.cuboid-volume.cuboid-large"; // seed 1978 asks 8 by 3 by 6, seed 756 7 by 5 by 2

    private async Task<JsonElement> Get(string url)
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync(url));
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData(Small, "7", "cuboid(2, 4, 4)", 2, 4, 4, 32)]
    [InlineData(Medium, "195", "cuboid(3, 5, 4)", 3, 5, 4, 60)]
    [InlineData(Large, "1978", "cuboid(8, 3, 6)", 8, 3, 6, 144)]
    [InlineData(Large, "756", "cuboid(7, 5, 2)", 7, 5, 2, 70)]
    public async Task An_instance_carries_the_question_and_its_answer_is_asked_for_separately(string definition, string seed, string prompt, int a, int b, int c, int x)
    {
        var root = await Get($"/api/instances/{definition}/1/{seed}");
        Assert.Equal(("cuboid-volume", prompt), (root.GetProperty("form").GetString(), root.GetProperty("prompt").GetString()));
        Assert.Equal((a, b, c), (root.GetProperty("a").GetInt32(), root.GetProperty("b").GetInt32(), root.GetProperty("c").GetInt32()));
        Assert.False(root.TryGetProperty("x", out _));

        var answer = (await Get($"/api/instances/{definition}/1/{seed}/answer")).GetProperty("answer");
        Assert.Equal(("integer", x), (answer.GetProperty("kind").GetString(), answer.GetProperty("value").GetInt32()));
    }

    [Theory]
    [InlineData(Large, "756", "70", "correct", "cuboid.correct")]
    [InlineData(Large, "756", "35", "incorrect", "cuboid.face")]
    [InlineData(Large, "756", "14", "incorrect", "cuboid.face")]
    [InlineData(Large, "756", "10", "incorrect", "cuboid.face")]
    [InlineData(Large, "756", "118", "incorrect", "cuboid.surface")] // 2 · (35 + 10 + 14)
    [InlineData(Large, "756", "71", "incorrect", "cuboid.generic")]
    [InlineData(Medium, "195", "12", "incorrect", "cuboid.face")] // 3 · 4
    [InlineData(Large, "756", "x", "invalid-response", "invalid.notAnInteger")]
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
    public async Task The_sides_added_get_their_code()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Medium, version = 1, seed = "195" }, artifact = new { kind = "integer", originalText = "12" } });
        using var face = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("cuboid.face", face.RootElement.GetProperty("code").GetString()); // 3 + 5 + 4 is also 3 · 4: the face comes first
        response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Large, version = 1, seed = "1978" }, artifact = new { kind = "integer", originalText = "17" } });
        using var added = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("cuboid.added", added.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_help_finds_a_layer_and_names_the_volume_last()
    {
        var opening = await Get($"/api/instances/{Large}/1/756/steps/help/0");
        Assert.Equal(("cuboid-layers", 3, false), (opening.GetProperty("representation").GetString(), opening.GetProperty("count").GetInt32(), opening.GetProperty("reveals").GetBoolean()));
        Assert.Equal(7, opening.GetProperty("visual").GetProperty("length").GetInt32());
        Assert.False(opening.GetProperty("visual").TryGetProperty("x", out _));
        var layer = await Get($"/api/instances/{Large}/1/756/steps/help/1");
        Assert.Equal(35, layer.GetProperty("visual").GetProperty("base").GetInt32());
        var closing = await Get($"/api/instances/{Large}/1/756/steps/help/2");
        Assert.True(closing.GetProperty("reveals").GetBoolean());
        Assert.Equal(70, closing.GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("cuboid-volume?a=3&b=2&c=2", 12)]
    [InlineData("cuboid-volume?a=5&b=2&c=3", 30)]
    public async Task A_lesson_visual_gives_every_value_so_the_app_computes_nothing(string query, int x)
    {
        var steps = (await Get($"/api/visuals/{query}")).GetProperty("steps");
        Assert.Equal(3, steps.GetArrayLength());
        Assert.Equal(x, steps[2].GetProperty("visual").GetProperty("x").GetInt32());
    }

    [Theory]
    [InlineData("cuboid-volume?a=1&b=1&c=1")] // a single cube
    [InlineData("cuboid-volume?a=11&b=2&c=2")]
    [InlineData("cuboid-volume?a=3&b=2")]
    public async Task Questions_the_working_cannot_show_are_refused(string query)
    {
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/visuals/{query}")).StatusCode);
    }
}
