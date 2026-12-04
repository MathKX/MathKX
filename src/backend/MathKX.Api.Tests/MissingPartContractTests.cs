using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MathKX.Api.Tests;

/// <summary>Practice of a + ? = 10 over the service (specs/014): the form, validation, ten-frame steps, pool, answer, and lesson.</summary>
public sealed class MissingPartContractTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Definition = "numbers.number-bonds.missing-part";

    [Fact]
    public async Task A_missing_part_instance_names_its_form_and_never_its_answer()
    {
        using var client = factory.CreateClient();
        // Seed 15 draws the part 7 (MissingPartTests' golden seeds).
        using var document = JsonDocument.Parse(await client.GetStringAsync($"/api/instances/{Definition}/1/15"));
        var root = document.RootElement;
        Assert.Equal(7, root.GetProperty("a").GetInt32());
        Assert.Equal(10, root.GetProperty("b").GetInt32());
        Assert.Equal("missing-part", root.GetProperty("form").GetString());
        Assert.Equal("7 + ? = 10", root.GetProperty("prompt").GetString());
        Assert.Equal("numbers.number-bonds-to-ten", root.GetProperty("skill").GetString());
        Assert.Equal(["ten-frame"], root.GetProperty("representations").GetProperty("help").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal("missing-part-answer", root.GetProperty("validator").GetProperty("name").GetString());
        Assert.Equal("missing-part-to-ten", root.GetProperty("generator").GetProperty("name").GetString());
        Assert.DoesNotContain(Names(root), name => name is "x" or "sum" or "c" or "d");

        // The number bonds lesson shows every bond, so it shows this answer too (FR-003).
        var lesson = Assert.Single(root.GetProperty("lessons").EnumerateArray());
        Assert.Equal("number-bonds-to-ten", lesson.GetProperty("id").GetString());
        Assert.True(lesson.GetProperty("discloses").GetBoolean());
    }

    [Theory]
    [InlineData("3", "correct", "bond.correct")]
    [InlineData("10", "incorrect", "bond.total")]
    [InlineData("17", "incorrect", "bond.added")]
    [InlineData("7", "incorrect", "bond.part")]
    [InlineData("4", "incorrect", "bond.offByOne")]
    [InlineData("6", "incorrect", "bond.generic")]
    [InlineData("tre", "invalid-response", "invalid.notAnInteger")]
    public async Task Validation_judges_the_missing_part_and_only_a_correct_result_carries_it(string text, string status, string code)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/validations", new { identity = new { definitionId = Definition, version = 1, seed = "15" }, artifact = new { kind = "integer", originalText = text } });
        response.EnsureSuccessStatusCode();
        using var result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = result.RootElement;
        Assert.Equal(status, root.GetProperty("status").GetString());
        Assert.Equal(code, root.GetProperty("code").GetString());
        Assert.Equal("missing-part-answer", root.GetProperty("validator").GetProperty("name").GetString());
        Assert.Equal(status == "correct", Names(root).Contains("x"));
    }

    [Fact]
    public async Task The_ten_frame_help_has_three_steps_and_only_the_last_names_the_part()
    {
        using var client = factory.CreateClient();
        for (var index = 0; index < 3; index++)
        {
            using var step = JsonDocument.Parse(await client.GetStringAsync($"/api/instances/{Definition}/1/15/steps/help/{index}"));
            var root = step.RootElement;
            Assert.Equal("ten-frame", root.GetProperty("representation").GetString());
            Assert.Equal(3, root.GetProperty("count").GetInt32());
            Assert.Equal(index == 2, root.GetProperty("reveals").GetBoolean());
            Assert.Equal(index == 2, Names(root).Contains("x"));
            Assert.Equal(10, root.GetProperty("visual").GetProperty("frame").GetArrayLength());
        }

        using var last = JsonDocument.Parse(await client.GetStringAsync($"/api/instances/{Definition}/1/15/steps/explanation/2"));
        Assert.Equal(3, last.RootElement.GetProperty("text").GetProperty("values").GetProperty("x").GetInt32());
    }

    [Fact]
    public async Task The_pool_lists_all_eleven_bonds_with_operands_only()
    {
        using var client = factory.CreateClient();
        var body = await client.GetStringAsync($"/api/definitions/{Definition}/1/pool");
        using var pool = JsonDocument.Parse(body);
        var questions = pool.RootElement.GetProperty("questions").EnumerateArray().ToList();
        Assert.Equal(Enumerable.Range(0, 11), questions.Select(q => q.GetProperty("a").GetInt32()));
        Assert.All(questions, q => Assert.Equal(10, q.GetProperty("b").GetInt32()));
        Assert.DoesNotContain(Names(pool.RootElement), name => name is "x" or "sum");
    }

    [Fact]
    public async Task The_answer_names_the_form_and_gives_the_missing_part()
    {
        using var client = factory.CreateClient();
        using var answer = JsonDocument.Parse(await client.GetStringAsync($"/api/instances/{Definition}/1/15/answer"));
        var root = answer.RootElement;
        Assert.Equal("missing-part", root.GetProperty("form").GetString());
        Assert.Equal(7, root.GetProperty("a").GetInt32());
        Assert.Equal(10, root.GetProperty("b").GetInt32());
        Assert.Equal(3, root.GetProperty("answer").GetProperty("value").GetInt32());
    }

    private static HashSet<string> Names(JsonElement element)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        Collect(element, names);
        return names;
    }

    private static void Collect(JsonElement element, HashSet<string> names)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    names.Add(property.Name);
                    Collect(property.Value, names);
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    Collect(item, names);
                }

                break;
        }
    }
}
