using MathKX.Content;
using MathKX.Domain.Content;

namespace MathKX.Domain.Tests.Content;

/// <summary>Loads the repository's own content/ and checks the loader against spec 001's pilot files.</summary>
public sealed class ContentCatalogTests
{
    [Fact]
    public void Loads_the_pilot_content()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);

        // Sizes come from the files themselves, so a new topic changes content only (specs/015).
        Assert.Equal(Files("skills"), catalog.Skills.Count);
        Assert.True(catalog.Skills.ContainsKey("numbers.number-bonds-to-ten"));
        var addition = catalog.Skills["numbers.addition-within-20"];
        Assert.Equal(["numbers.number-bonds-to-ten"], addition.Prerequisites);
        Assert.NotNull(addition.Ladder);
        Assert.Equal(2, addition.Ladder!.Count);
        Assert.Equal("numbers.addition.within-10", addition.Ladder[0].Definition);

        Assert.Equal(Files("exercises/numbers") + Files("exercises/algebra") + Files("exercises/geometry") + Files("exercises/statistics") + Files("exercises/functions"), catalog.Definitions.Count);
        Assert.True(catalog.Definitions.ContainsKey("numbers.addition.within-10@1"));
        Assert.True(catalog.Definitions.ContainsKey("algebra.one-step.within-10@1"));
        Assert.True(catalog.Definitions.ContainsKey("algebra.one-step.to-15@1"));
        Assert.True(catalog.Definitions.ContainsKey("algebra.one-step.times@1"));
        Assert.True(catalog.Definitions.ContainsKey("algebra.two-step.within-20@1"));
        Assert.True(catalog.Definitions.ContainsKey("algebra.both-sides.within-20@1"));
        Assert.True(catalog.Definitions.ContainsKey("numbers.addition.crossing-ten@1"));
        Assert.True(catalog.Definitions.ContainsKey("numbers.addition.four-plus-four@1"));
        Assert.False(catalog.Definitions.ContainsKey("algebra.linear-equations.basic@1"), "the 0.1 example is skipped by schema name");

        Assert.True(catalog.Definitions.ContainsKey("numbers.number-bonds.missing-part@1"));

        Assert.Equal(Entries("generators"), catalog.Generators.Count);
        Assert.Equal(Entries("validators"), catalog.Validators.Count);
        Assert.Equal(Entries("representations"), catalog.Representations.Count);
        Assert.Equal(Entries("visual-components"), catalog.VisualComponents.Count);
        Assert.Equal(Entries("misconception-codes"), catalog.MisconceptionCodes.Count);

        Assert.Equal(Directory.GetDirectories(Path.Combine(RepositoryContent.Root, "lessons")).Select(Path.GetFileName).Order(StringComparer.Ordinal), catalog.Lessons.Keys.Order(StringComparer.Ordinal));
        var lesson = catalog.Lessons["number-bonds-to-ten"];
        Assert.Equal(3, lesson.Practice.Count);
        Assert.Equal("Tiervenner – tall som blir 10", catalog.FrontMatter(lesson.Id, "nb").Title);
        Assert.Equal("Number bonds to ten", catalog.FrontMatter(lesson.Id, "en").Title);
        Assert.StartsWith("You will learn", catalog.FrontMatter(lesson.Id, "en").Objective, StringComparison.Ordinal);
    }

    private static int Files(string folder) => Directory.GetFiles(Path.Combine(RepositoryContent.Root, folder), "*.json", SearchOption.AllDirectories).Length;

    private static int Entries(string registry) =>
        System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryContent.Root, "registry", $"{registry}.json")))!["entries"]!.AsArray().Count;

    [Fact]
    public void Loads_the_pilot_check()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);

        Assert.Equal(Files("checks"), catalog.Checks.Count);
        var check = catalog.Checks["numbers.addition.check-within-20@1"];
        Assert.Equal("numbers.addition.check-within-20@1", check.Key);
        Assert.Equal("numbers.addition-within-20", check.Skill);
        Assert.Equal(new Localized("Tiervenner og addisjon", "Number bonds and addition"), check.Title);
        Assert.Equal(new Localized("Addisjon innenfor ti og over tieren", "Addition within ten and across ten"), check.Scope);
        Assert.Equal(
            [
                new CheckQuestion("numbers.addition.within-10", 1, "22"),
                new CheckQuestion("numbers.addition.within-10", 1, "24"),
                new CheckQuestion("numbers.addition.crossing-ten", 1, "105"),
                new CheckQuestion("numbers.addition.crossing-ten", 1, "62"),
            ],
            check.Questions);
        Assert.Equal("numbers.addition.within-10@1", check.Questions[0].Key);
    }

    [Fact]
    public void Lists_the_newest_version_of_each_check()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        var second = Path.Combine(temp.Root, "checks/numbers/addition-within-20-v2.json");
        var check = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(temp.Root, "checks/numbers/addition-within-20.json")))!;
        check["version"] = 2;
        File.WriteAllText(second, check.ToJsonString());

        var catalog = ContentLoader.Load(temp.Root);

        Assert.Equal(Files("checks") + 1, catalog.Checks.Count);
        var latest = Assert.Single(catalog.LatestChecks(), c => c.Id == "numbers.addition.check-within-20");
        Assert.Equal("numbers.addition.check-within-20@2", latest.Key);
        Assert.Equal(Files("checks"), catalog.LatestChecks().Count());
    }

    [Fact]
    public void A_duplicate_check_identity_fails_the_load_naming_the_second_file()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.Copy(Path.Combine(temp.Root, "checks/numbers/addition-within-20.json"), Path.Combine(temp.Root, "checks/numbers/copy.json"));

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Equal("checks/numbers/copy.json", error.Path);
        Assert.Contains("numbers.addition.check-within-20@1", error.Message, StringComparison.Ordinal);
    }

    // specs/006 tasks T041: a check's broken reference fails the load with the check's file, as a lesson's does.
    [Theory]
    [InlineData("\"skill\": \"numbers.addition-within-20\"", "\"skill\": \"numbers.nope\"", "skill numbers.nope is not a defined skill")]
    [InlineData("\"definition\": \"numbers.addition.crossing-ten\", \"version\": 1, \"seed\": \"62\"", "\"definition\": \"numbers.addition.nope\", \"version\": 1, \"seed\": \"62\"", "questions[3]: numbers.addition.nope@1 is not a pilot exercise definition")]
    [InlineData("\"definition\": \"numbers.addition.crossing-ten\", \"version\": 1, \"seed\": \"62\"", "\"definition\": \"numbers.addition.crossing-ten\", \"version\": 1", "questions[3]: numbers.addition.crossing-ten@1 is generated; give the seed of the question")]
    [InlineData("\"definition\": \"numbers.addition.crossing-ten\", \"version\": 1, \"seed\": \"62\"", "\"definition\": \"numbers.addition.four-plus-four\", \"version\": 1, \"seed\": \"62\"", "questions[3]: numbers.addition.four-plus-four@1 is a fixed task; remove the seed")]
    public void A_check_with_a_broken_reference_fails_the_load_naming_its_file(string original, string broken, string message)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("checks/numbers/addition-within-20.json", text =>
        {
            Assert.Contains(original, text, StringComparison.Ordinal); // the rewrite must change the file
            return text.Replace(original, broken, StringComparison.Ordinal);
        });

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Equal("checks/numbers/addition-within-20.json", error.Path);
        Assert.Equal($"checks/numbers/addition-within-20.json: {message}", error.Message);
    }

    [Fact]
    public void Definition_bounds_and_registry_entries_are_typed()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);
        var within = catalog.Definitions["numbers.addition.within-10@1"];
        Assert.Equal("generated", within.Source);
        Assert.NotNull(within.Generator);
        Assert.Equal(new Bounds(1, 9), within.Generator!.Parameters["operand"]);
        Assert.Equal(new Bounds(2, 10), within.Generator.Parameters["sum"]);
        var generator = catalog.Generators["addition-pair@1"];
        Assert.Equal("sum-of-two-operands", generator.Relation);
        Assert.Equal("operand", generator.Parameters["operand"].Quantity);
        var fixedTask = catalog.Definitions["numbers.addition.four-plus-four@1"];
        Assert.Equal(4, fixedTask.Instance!.Prompt["a"]);
        Assert.Equal(8, fixedTask.Instance.Validation["answer"].GetInt32());
    }

    [Fact]
    public void Fails_fast_with_the_path_when_a_definition_names_an_unregistered_generator()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("exercises/numbers/addition-within-10.json", text => text.Replace("\"name\": \"addition-pair\"", "\"name\": \"addition-pear\"", StringComparison.Ordinal));

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Contains("addition-within-10.json", error.Path, StringComparison.Ordinal);
        Assert.Contains("addition-pear@1", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_error_names_the_definition_file_of_the_content_being_loaded()
    {
        // Loading the repository first used to fill a static path cache shared by every Load (and every thread).
        ContentLoader.Load(RepositoryContent.Root);
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.Move(Path.Combine(temp.Root, "exercises/numbers/addition-within-10.json"), Path.Combine(temp.Root, "exercises/numbers/moved-within-10.json"));
        temp.Rewrite("exercises/numbers/moved-within-10.json", text => text.Replace("\"name\": \"addition-pair\"", "\"name\": \"addition-pear\"", StringComparison.Ordinal));

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Equal("exercises/numbers/moved-within-10.json", error.Path);
    }

    [Fact]
    public void Loads_in_parallel_without_shared_state()
    {
        // Test classes load content in parallel; a shared cache corrupted under that load on CI (PR 39).
        var catalogs = new ContentCatalog[32];
        Parallel.For(0, catalogs.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount * 2) }, i => catalogs[i] = ContentLoader.Load(RepositoryContent.Root));

        Assert.All(catalogs, catalog => Assert.Equal(Files("exercises/numbers") + Files("exercises/algebra") + Files("exercises/geometry") + Files("exercises/statistics") + Files("exercises/functions"), catalog.Definitions.Count));
    }

    [Theory]
    [InlineData("---\ntitle: \"Quoted: title\"\nobjective: 'Single quoted'\n---\n# Body\n", "Quoted: title", "Single quoted")]
    [InlineData("---\ntitle: Folded\nobjective: >-\n  First line\n  second line\n---\n", "Folded", "First line second line")]
    [InlineData("---\ntitle: With comment # not part of the value\nobjective: Plain\n---\n", "With comment", "Plain")]
    public void Reads_front_matter_with_yaml_semantics(string markdown, string title, string objective)
    {
        var frontMatter = FrontMatterReader.Read(markdown, "nb.md");

        Assert.Equal(title, frontMatter.Title);
        Assert.Equal(objective, frontMatter.Objective);
    }

    [Fact]
    public void Front_matter_without_the_required_keys_fails_with_the_file()
    {
        var error = Assert.Throws<ContentLoadException>(() => FrontMatterReader.Read("---\ntitle: Only\n---\n", "en.md"));
        Assert.Equal("en.md", error.Path);
        Assert.Contains("objective", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Keeps_each_translation_and_the_lesson_assets()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);
        const string id = "number-bonds-to-ten";
        var folder = Path.Combine(RepositoryContent.Root, "lessons", id);

        foreach (var language in new[] { "nb", "en" })
        {
            var translation = catalog.Translation(id, language);
            Assert.Equal(language, translation.Language);
            Assert.Equal($"{language}.md", translation.File);
            Assert.Equal(File.ReadAllText(Path.Combine(folder, $"{language}.md")), translation.Markdown);
            Assert.Equal(catalog.FrontMatter(id, language), translation.FrontMatter);
        }

        Assert.Equal(["ten-frame-3-7.svg"], catalog.Assets(id));
    }

    [Fact]
    public void Finds_the_lessons_that_list_a_definition()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);

        Assert.Equal(["number-bonds-to-ten"], catalog.LessonsForDefinition("numbers.addition.within-10@1").Select(l => l.Id));
        Assert.Equal(["number-bonds-to-ten"], catalog.LessonsForDefinition("numbers.addition.crossing-ten@1").Select(l => l.Id));
        Assert.Empty(catalog.LessonsForDefinition("numbers.addition.four-plus-four@1"));
        Assert.Empty(catalog.LessonsForDefinition("numbers.addition.within-10@2"));
    }

    [Fact]
    public void Every_skill_has_a_name_in_both_languages()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);

        Assert.All(catalog.Skills.Values, skill =>
        {
            Assert.False(string.IsNullOrWhiteSpace(skill.Name.Nb), skill.Id);
            Assert.False(string.IsNullOrWhiteSpace(skill.Name.En), skill.Id);
        });
        Assert.Equal("Addition within 20", catalog.Skills["numbers.addition-within-20"].Name.En);
    }

    // specs/105: the lesson list is built from the areas, so a lesson in none must stop the service, not vanish.
    [Fact]
    public void Puts_every_lesson_in_exactly_one_area()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);

        Assert.Equal(catalog.Lessons.Keys.Order(StringComparer.Ordinal), catalog.Areas.SelectMany(a => a.Lessons).Order(StringComparer.Ordinal));
        Assert.Equal(("whole-numbers", "Hele tall", "Whole numbers"), (catalog.Areas[0].Id, catalog.Areas[0].Name.Nb, catalog.Areas[0].Name.En));
    }

    [Theory]
    [InlineData("\"place-value\",", "", "lesson place-value is in no area")]
    [InlineData("\"place-value\",", "\"nope\",", "area whole-numbers: nope is not a defined lesson")]
    [InlineData("\"place-value\",", "\"place-value\", \"place-value\",", "area whole-numbers: place-value is listed already")]
    [InlineData("\"nb\": \"Hele tall\"", "\"nb\": \" \"", "area whole-numbers: a name in nb and en is required")]
    [InlineData("\"areas\": [", "\"areas\": [{ \"id\": \"empty\", \"name\": { \"nb\": \"a\", \"en\": \"a\" } },", "area empty: it has no lessons")]
    public void Fails_fast_on_areas_that_do_not_fit_the_lessons(string original, string broken, string message)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("lesson-areas.json", text =>
        {
            Assert.Contains(original, text, StringComparison.Ordinal); // the rewrite must change the file
            return text.Replace(original, broken, StringComparison.Ordinal);
        });

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Equal($"lesson-areas.json: {message}", error.Message);
    }

    [Fact]
    public void Fails_fast_without_the_areas_or_with_them_in_another_file()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        File.Move(Path.Combine(temp.Root, "lesson-areas.json"), Path.Combine(temp.Root, "other.json"));
        Assert.Equal("other.json: the lesson areas belong in lesson-areas.json", Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root)).Message);

        File.Delete(Path.Combine(temp.Root, "other.json"));
        Assert.Contains("is in no area", Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Lists_the_definitions_of_each_skill()
    {
        var catalog = ContentLoader.Load(RepositoryContent.Root);

        Assert.Equal(
            ["numbers.addition.crossing-ten@1", "numbers.addition.four-plus-four@1", "numbers.addition.within-10@1"],
            catalog.DefinitionsForSkill("numbers.addition-within-20"));
        Assert.Equal(["numbers.number-bonds.missing-part@1"], catalog.DefinitionsForSkill("numbers.number-bonds-to-ten"));
        Assert.Empty(catalog.DefinitionsForSkill("numbers.unknown"));
    }

    [Fact]
    public void Fails_fast_with_the_path_when_a_skill_has_no_name()
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("skills/numbers.powers.json", text => System.Text.RegularExpressions.Regex.Replace(text, "\"name\":\\s*\\{[^}]*\\},?", ""));

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Contains("numbers.powers.json", error.Path, StringComparison.Ordinal);
        Assert.Contains("name", error.Message, StringComparison.Ordinal);
    }

    /// <summary>A question the figures cannot draw is refused, also when it lists no help (specs/016).</summary>
    [Theory]
    [InlineData("more-parts", """{ "a": 2, "b": 4, "c": 6 }""", "3", "one a multiple of the other")]
    [InlineData("more-parts", """{ "a": 1, "b": 2, "c": 14 }""", "7", "from 2 to 12")]
    [InlineData("read-a-bar", """{ "a": 1, "b": 1000 }""", "\"1/1000\"", "from 2 to 12")]
    [InlineData("add-fractions", """{ "a": 1, "b": 2, "c": 13 }""", "\"3/13\"", "from 2 to 12")]
    [InlineData("subtract-fractions", """{ "a": 3, "b": 2, "c": 13 }""", "\"1/13\"", "from 2 to 12")]
    [InlineData("one-part-of-a-number", """{ "a": 1, "b": 4, "c": 13 }""", "3", "c equal to b parts of 2 to 20")]
    [InlineData("one-part-of-a-number", """{ "a": 1, "b": 4 }""", "3", "c equal to b parts of 2 to 20")]
    [InlineData("read-a-grid", """{ "a": 5, "b": 10 }""", "5", "b 100")]
    [InlineData("fraction-as-percent", """{ "a": 1, "b": 3 }""", "33", "one of 2, 4, 5, and 10")]
    [InlineData("one-part-percent", """{ "a": 15, "b": 80 }""", "12", "a one of 10, 20, 25")]
    [InlineData("one-part-percent", """{ "a": 25, "b": 30 }""", "7", "parts of 2 to 20")]
    public void Fails_fast_on_a_fixed_fraction_no_figure_can_draw(string file, string prompt, string answer, string reason)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite($"exercises/numbers/{file}.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": {{prompt}}, "validation": { "answer": {{answer}} } }""");
            definition["representations"] = System.Text.Json.Nodes.JsonNode.Parse("""{ "help": [], "explanation": [] }""");
            return definition.ToJsonString();
        });

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Contains($"{file}.json", error.Path, StringComparison.Ordinal);
        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("count-around", """{ "a": 11, "b": 3 }""", "16", "from 1 to 10")]
    [InlineData("area-from-sides", """{ "a": 21, "b": 3 }""", "63", "from 1 to 20")]
    [InlineData("l-area", """{ "a": 8, "b": 5, "c": 8, "d": 2 }""", "24", "c from 1 to a − 1")]
    [InlineData("l-perimeter", """{ "a": 8, "b": 5 }""", "26", "c from 1 to a − 1")]
    public void Fails_fast_on_a_fixed_shape_no_figure_can_draw(string file, string prompt, string answer, string reason)
    {
        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite($"exercises/geometry/{file}.json", text =>
        {
            var definition = System.Text.Json.Nodes.JsonNode.Parse(text)!.AsObject();
            definition.Remove("generator");
            definition["source"] = "fixed";
            definition["instance"] = System.Text.Json.Nodes.JsonNode.Parse($$"""{ "prompt": {{prompt}}, "validation": { "answer": {{answer}} } }""");
            definition["representations"] = System.Text.Json.Nodes.JsonNode.Parse("""{ "help": [], "explanation": [] }""");
            return definition.ToJsonString();
        });

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(temp.Root));

        Assert.Contains($"{file}.json", error.Path, StringComparison.Ordinal);
        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ignores_dotfiles_in_assets()
    {
        using var content = new TempContent();
        content.CopyRepositoryContent();
        File.WriteAllText(Path.Combine(content.Root, "lessons", "number-bonds-to-ten", "assets", ".gitkeep"), "");

        Assert.Equal(["ten-frame-3-7.svg"], ContentLoader.Load(content.Root).Assets("number-bonds-to-ten"));
    }

    [Theory]
    [InlineData("bad name.svg")]
    [InlineData("-dash.svg")]
    public void Fails_fast_on_an_asset_name_outside_the_rule(string name)
    {
        using var content = new TempContent();
        content.CopyRepositoryContent();
        File.WriteAllText(Path.Combine(content.Root, "lessons", "number-bonds-to-ten", "assets", name), "<svg/>");

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(content.Root));
        Assert.Equal($"lessons/number-bonds-to-ten/assets/{name}", error.Path);
    }

    [Fact]
    public void Fails_fast_on_a_symlinked_asset()
    {
        using var content = new TempContent();
        content.CopyRepositoryContent();
        var outside = Path.Combine(content.Root, "outside-secret.txt");
        File.WriteAllText(outside, "not lesson content");
        var link = Path.Combine(content.Root, "lessons", "number-bonds-to-ten", "assets", "leak.svg");
        if (!TryCreateLink(() => File.CreateSymbolicLink(link, outside)))
        {
            return; // this machine cannot create symbolic links (Windows without the privilege); CI on Linux runs it
        }

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(content.Root));
        Assert.Equal("lessons/number-bonds-to-ten/assets/leak.svg", error.Path);
        Assert.Contains("link", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Fails_fast_on_a_symlinked_assets_folder()
    {
        using var content = new TempContent();
        content.CopyRepositoryContent();
        var assets = Path.Combine(content.Root, "lessons", "number-bonds-to-ten", "assets");
        var elsewhere = Path.Combine(content.Root, "elsewhere");
        Directory.Move(assets, elsewhere);
        if (!TryCreateLink(() => Directory.CreateSymbolicLink(assets, elsewhere)))
        {
            return; // see above
        }

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(content.Root));
        Assert.Equal("lessons/number-bonds-to-ten/assets", error.Path);
    }

    private static bool TryCreateLink(Action create)
    {
        try
        {
            create();
            return true;
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    [Fact]
    public void Fails_fast_on_a_folder_inside_assets()
    {
        using var content = new TempContent();
        content.CopyRepositoryContent();
        Directory.CreateDirectory(Path.Combine(content.Root, "lessons", "number-bonds-to-ten", "assets", "nested"));

        var error = Assert.Throws<ContentLoadException>(() => ContentLoader.Load(content.Root));
        Assert.Equal("lessons/number-bonds-to-ten/assets/nested", error.Path);
    }
}
