using System.Text.Json;
using System.Text.RegularExpressions;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Validators;

namespace MathKX.Content;

/// <summary>
/// Loads content/ into a <see cref="ContentCatalog"/>: registries, skills, pilot definitions, lessons,
/// each translation's front matter, self-checks, and the lesson areas. Schemas are not re-validated here (the content checks in CI do that);
/// the loader fails fast with the file path on anything it cannot use.
/// </summary>
public static class ContentLoader
{
    private const string TemplatesDirectory = "_templates";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static ContentCatalog Load(string contentRoot)
    {
        var root = Path.GetFullPath(contentRoot);
        if (!Directory.Exists(root))
        {
            throw new ContentLoadException(root, "content root does not exist");
        }

        var generators = new Dictionary<string, GeneratorEntry>(StringComparer.Ordinal);
        var validators = new Dictionary<string, ValidatorEntry>(StringComparer.Ordinal);
        var representations = new Dictionary<string, RepresentationEntry>(StringComparer.Ordinal);
        var components = new Dictionary<string, VisualComponentEntry>(StringComparer.Ordinal);
        var codes = new Dictionary<string, MisconceptionCodeEntry>(StringComparer.Ordinal);
        var skills = new Dictionary<string, Skill>(StringComparer.Ordinal);
        var definitions = new Dictionary<string, ExerciseDefinition>(StringComparer.Ordinal);
        var definitionFiles = new Dictionary<string, string>(StringComparer.Ordinal); // id@version -> the file it was read from
        var lessons = new Dictionary<string, LessonMetadata>(StringComparer.Ordinal);
        var translations = new Dictionary<(string, string), LessonTranslation>();
        var assets = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var checks = new Dictionary<string, SelfCheck>(StringComparer.Ordinal);
        var checkFiles = new Dictionary<string, string>(StringComparer.Ordinal); // id@version -> the file it was read from
        IReadOnlyList<LessonArea>? areas = null;

        foreach (var file in EnumerateJson(root))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            using var document = ParseDocument(file, relative);
            var schema = SchemaName(document, relative);
            switch (schema)
            {
                case "registry.schema.json":
                    LoadRegistry(document, relative, generators, validators, representations, components, codes);
                    break;
                case "skill.schema.json":
                    var skill = Deserialize<Skill>(document, relative);
                    if (string.IsNullOrWhiteSpace(skill.Name?.Nb) || string.IsNullOrWhiteSpace(skill.Name?.En))
                    {
                        // The validator reports this first in CI; the loader refuses rather than show an ID to a learner.
                        throw new ContentLoadException(relative, "skill name in nb and en is required");
                    }

                    Add(skills, skill, s => s.Id, relative);
                    break;
                case "exercise-definition.pilot.schema.json":
                    var definition = Deserialize<ExerciseDefinition>(document, relative);
                    Add(definitions, definition, d => d.Key, relative);
                    definitionFiles[definition.Key] = relative;
                    break;
                case "lesson.schema.json":
                    var lesson = Deserialize<LessonMetadata>(document, relative);
                    Add(lessons, lesson, l => l.Id, relative);
                    var folder = Path.GetDirectoryName(file)!;
                    foreach (var (language, name) in new[] { ("nb", lesson.Translations.Nb), ("en", lesson.Translations.En) })
                    {
                        var translation = Path.Combine(folder, name);
                        var translationRelative = Path.GetRelativePath(root, translation).Replace('\\', '/');
                        if (!File.Exists(translation))
                        {
                            throw new ContentLoadException(translationRelative, "translation file does not exist");
                        }

                        var markdown = File.ReadAllText(translation);
                        translations[(lesson.Id, language)] = new LessonTranslation(language, name, markdown, FrontMatterReader.Read(markdown, translationRelative), LessonFactsReader.Read(markdown));
                    }

                    assets[lesson.Id] = ListAssets(Path.Combine(folder, "assets"), root);

                    break;
                case "self-check.pilot.schema.json":
                    var check = Deserialize<SelfCheck>(document, relative);
                    Add(checks, check, c => c.Key, relative);
                    checkFiles[check.Key] = relative;
                    break;
                case "lesson-areas.schema.json":
                    if (relative != AreasFile)
                    {
                        throw new ContentLoadException(relative, $"the lesson areas belong in {AreasFile}");
                    }

                    areas = Deserialize<LessonAreasFile>(document, relative).Areas;
                    break;
                case "exercise.schema.json":
                    break; // the exploratory 0.1 example is not resolvable content
                default:
                    throw new ContentLoadException(relative, $"unknown schema {schema}");
            }
        }

        CheckReferences(definitions, definitionFiles, generators, validators, representations, codes);
        CheckCheckReferences(checks, checkFiles, skills, definitions);
        CheckAreas(areas, lessons);

        return new ContentCatalog(generators, validators, representations, components, codes, skills, definitions, lessons, translations, assets, checks, areas ?? []);
    }

    private const string AreasFile = "lesson-areas.json";

    private sealed record LessonAreasFile(IReadOnlyList<LessonArea> Areas);

    /// <summary>
    /// Every lesson is in exactly one area (specs/105): the list is built from the areas, so a lesson in none would be
    /// left out of it without a word. The order inside an area is for the content check.
    /// </summary>
    private static void CheckAreas(IReadOnlyList<LessonArea>? areas, Dictionary<string, LessonMetadata> lessons)
    {
        var placed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var area in areas ?? [])
        {
            if (string.IsNullOrWhiteSpace(area.Name?.Nb) || string.IsNullOrWhiteSpace(area.Name?.En))
            {
                throw new ContentLoadException(AreasFile, $"area {area.Id}: a name in nb and en is required");
            }

            if (area.Lessons is not { Count: > 0 })
            {
                throw new ContentLoadException(AreasFile, $"area {area.Id}: it has no lessons");
            }

            foreach (var id in area.Lessons)
            {
                if (!lessons.ContainsKey(id))
                {
                    throw new ContentLoadException(AreasFile, $"area {area.Id}: {id} is not a defined lesson");
                }

                if (!placed.Add(id))
                {
                    throw new ContentLoadException(AreasFile, $"area {area.Id}: {id} is listed already");
                }
            }
        }

        if (lessons.Keys.Order(StringComparer.Ordinal).FirstOrDefault(id => !placed.Contains(id)) is { } missing)
        {
            throw new ContentLoadException(AreasFile, $"lesson {missing} is in no area");
        }
    }

    private static readonly Regex AssetName = new("^[A-Za-z0-9][A-Za-z0-9._-]*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The file names a lesson may serve from its assets/ folder (specs/003 data-model.md): regular files directly
    /// inside, sorted ordinally; dotfiles are ignored; any other entry fails the load with its path. Links are refused,
    /// the folder itself included: the asset endpoint streams these files, and a link would let a lesson expose a file
    /// from anywhere on the server under a harmless name.
    /// </summary>
    private static IReadOnlyList<string> ListAssets(string folder, string root)
    {
        var folderInfo = new DirectoryInfo(folder);
        if (folderInfo.LinkTarget is not null || (folderInfo.Exists && folderInfo.Attributes.HasFlag(FileAttributes.ReparsePoint)))
        {
            throw new ContentLoadException(Path.GetRelativePath(root, folder).Replace('\\', '/'), "assets/ may not be a link");
        }

        if (!folderInfo.Exists)
        {
            return [];
        }

        var names = new List<string>();
        foreach (var entry in Directory.EnumerateFileSystemEntries(folder))
        {
            var name = Path.GetFileName(entry);
            if (name.StartsWith('.'))
            {
                continue;
            }

            var relative = Path.GetRelativePath(root, entry).Replace('\\', '/');
            var info = new FileInfo(entry);
            if (info.LinkTarget is not null || info.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new ContentLoadException(relative, "assets/ may not hold links");
            }

            if (Directory.Exists(entry))
            {
                throw new ContentLoadException(relative, "assets/ may only hold files, not folders");
            }

            if (!AssetName.IsMatch(name))
            {
                throw new ContentLoadException(relative, "asset names must match ^[A-Za-z0-9][A-Za-z0-9._-]*$");
            }

            names.Add(name);
        }

        names.Sort(StringComparer.Ordinal);
        return names;
    }

    private static IEnumerable<string> EnumerateJson(string root)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(root).OrderBy(e => e, StringComparer.Ordinal))
        {
            if (Directory.Exists(entry))
            {
                if (Path.GetFileName(entry) == TemplatesDirectory)
                {
                    continue;
                }

                foreach (var file in Directory.EnumerateFiles(entry, "*.json", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
                {
                    yield return file;
                }
            }
            else if (entry.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                yield return entry;
            }
        }
    }

    private static JsonDocument ParseDocument(string file, string relative)
    {
        try
        {
            return JsonDocument.Parse(File.ReadAllText(file));
        }
        catch (JsonException error)
        {
            throw new ContentLoadException(relative, $"invalid JSON: {error.Message}", error);
        }
    }

    private static string SchemaName(JsonDocument document, string relative)
    {
        if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("$schema", out var schema) || schema.ValueKind != JsonValueKind.String)
        {
            throw new ContentLoadException(relative, "missing \"$schema\"");
        }

        return Path.GetFileName(schema.GetString()!);
    }

    private static T Deserialize<T>(JsonDocument document, string relative)
    {
        try
        {
            return document.RootElement.Deserialize<T>(Json) ?? throw new ContentLoadException(relative, "empty document");
        }
        catch (JsonException error)
        {
            throw new ContentLoadException(relative, $"cannot read {typeof(T).Name}: {error.Message}", error);
        }
    }

    private static T[] DeserializeEntries<T>(JsonDocument document, string relative)
    {
        if (!document.RootElement.TryGetProperty("entries", out var entries))
        {
            throw new ContentLoadException(relative, "registry has no entries");
        }

        try
        {
            return entries.Deserialize<T[]>(Json) ?? [];
        }
        catch (JsonException error)
        {
            throw new ContentLoadException(relative, $"cannot read registry entries: {error.Message}", error);
        }
    }

    private static void LoadRegistry(
        JsonDocument document,
        string relative,
        Dictionary<string, GeneratorEntry> generators,
        Dictionary<string, ValidatorEntry> validators,
        Dictionary<string, RepresentationEntry> representations,
        Dictionary<string, VisualComponentEntry> components,
        Dictionary<string, MisconceptionCodeEntry> codes)
    {
        var kind = document.RootElement.TryGetProperty("kind", out var k) ? k.GetString() : null;
        switch (kind)
        {
            case "generators":
                foreach (var e in DeserializeEntries<GeneratorEntry>(document, relative)) Add(generators, e, x => x.Key, relative);
                break;
            case "validators":
                foreach (var e in DeserializeEntries<ValidatorEntry>(document, relative)) Add(validators, e, x => x.Key, relative);
                break;
            case "representations":
                foreach (var e in DeserializeEntries<RepresentationEntry>(document, relative)) Add(representations, e, x => x.Name, relative);
                break;
            case "visual-components":
                foreach (var e in DeserializeEntries<VisualComponentEntry>(document, relative)) Add(components, e, x => x.Type, relative);
                break;
            case "misconception-codes":
                foreach (var e in DeserializeEntries<MisconceptionCodeEntry>(document, relative)) Add(codes, e, x => x.Code, relative);
                break;
            default:
                throw new ContentLoadException(relative, $"unknown registry kind {kind}");
        }
    }

    private static void Add<T>(Dictionary<string, T> map, T item, Func<T, string> key, string relative)
    {
        var k = key(item);
        if (!map.TryAdd(k, item))
        {
            throw new ContentLoadException(relative, $"duplicate {k}");
        }
    }

    /// <summary>
    /// A self-check's references (specs/006 contracts/check-content.md "The loader"): its skill exists, each question's
    /// definition exists, and a seed is given exactly when that definition is generated. The service does not start otherwise.
    /// </summary>
    private static void CheckCheckReferences(
        Dictionary<string, SelfCheck> checks,
        Dictionary<string, string> checkFiles,
        Dictionary<string, Skill> skills,
        Dictionary<string, ExerciseDefinition> definitions)
    {
        foreach (var check in checks.Values)
        {
            var path = checkFiles[check.Key];
            if (!skills.ContainsKey(check.Skill))
            {
                throw new ContentLoadException(path, $"skill {check.Skill} is not a defined skill");
            }

            for (var i = 0; i < check.Questions.Count; i++)
            {
                var question = check.Questions[i];
                if (!definitions.TryGetValue(question.Key, out var definition))
                {
                    throw new ContentLoadException(path, $"questions[{i}]: {question.Key} is not a pilot exercise definition");
                }

                if (definition.IsFixed && question.Seed is not null)
                {
                    throw new ContentLoadException(path, $"questions[{i}]: {question.Key} is a fixed task; remove the seed");
                }

                if (!definition.IsFixed && question.Seed is null)
                {
                    throw new ContentLoadException(path, $"questions[{i}]: {question.Key} is generated; give the seed of the question");
                }
            }
        }
    }

    /// <summary>What a fixed fraction, percent, or shape prompt lacks, or null: for another form too.</summary>
    private static string? FractionProblem(string form, IReadOnlyDictionary<string, int> prompt)
    {
        // The question is a figure, or has one as its help, whether or not the definition lists a representation.
        bool Drawn(int? parts) => parts is int n && FractionFigure.Supports(n);
        int? Of(string name) => prompt.TryGetValue(name, out var value) ? value : null;
        var (a, b, c, d) = (Of("a"), Of("b"), Of("c"), Of("d"));
        return form switch
        {
            QuestionForms.FractionPart or QuestionForms.FractionPoint when !(a >= 1 && b > a && Drawn(b)) =>
                "a fixed fraction picture needs integers a and b with a at least 1, and b greater than a and from 2 to 12",
            QuestionForms.EqualFraction when !(a >= 1 && b > a && Drawn(b) && Drawn(c) && c != b && (b % c == 0 || c % b == 0) && a * c % b == 0) =>
                "a fixed a/b = ?/c needs integers a, b, and c with a at least 1, b greater than a, b and c from 2 to 12 with one a multiple of the other, and a · c a multiple of b",
            QuestionForms.FractionSum when !(a >= 1 && b >= 1 && (long?)a + b <= c && Drawn(c)) =>
                "a fixed a/c + b/c needs integers a, b, and c with a and b at least 1, a + b at most c, and c from 2 to 12",
            QuestionForms.FractionDifference when !(b >= 1 && a > b && c >= a && Drawn(c)) =>
                "a fixed a/c − b/c needs integers a, b, and c with b at least 1, a greater than b, and c at least a and from 2 to 12",
            QuestionForms.FractionOf when !(a >= 1 && b > a && Drawn(b) && c is int whole && PartSize.Supports(whole, b!.Value)) =>
                "a fixed a/b of c needs integers a, b, and c with a at least 1, b greater than a and from 2 to 12, and c equal to b parts of 2 to 20",
            QuestionForms.HundredGrid when !(a is >= 1 and < PercentParts.Whole && b == PercentParts.Whole) =>
                "a fixed grid needs integers a and b with a from 1 to 99 and b 100",
            QuestionForms.FractionPercent when !(a >= 1 && b > a && PercentParts.Supports(b!.Value)) =>
                "a fixed a/b = ? % needs integers a and b with a at least 1, and b greater than a and one of 2, 4, 5, and 10",
            QuestionForms.PercentOf when !(a is >= 1 and < PercentParts.Whole && b is int of && PercentParts.Supports(PercentParts.Of(a!.Value).Parts) && PartSize.Supports(of, PercentParts.Of(a!.Value).Parts)) =>
                "a fixed a % of b needs integers a and b with a one of 10, 20, 25, 30, 40, 50, 60, 70, 75, 80, and 90, and b cut by it into parts of 2 to 20",
            QuestionForms.GridPerimeter or QuestionForms.GridArea when !(a is int w && b is int h && RectangleFigure.OnGrid(w, h)) =>
                "a fixed rectangle on a grid needs integers a and b from 1 to 10",
            QuestionForms.SidePerimeter or QuestionForms.SideArea when !(a is int w && b is int h && RectangleFigure.WithSides(w, h)) =>
                "a fixed rectangle with its sides in cm needs integers a and b from 1 to 20",
            QuestionForms.LArea or QuestionForms.LPerimeter when !(a is int w && b is int h && c is int cw && d is int ch && LShapeFigure.Supports(w, h, cw, ch)) =>
                "a fixed L-shape needs integers a and b from 3 to 10, c from 1 to a − 1, and d from 1 to b − 1",
            QuestionForms.SquareNumber when !(a is int s && b is int e && PowerFigure.SquareSupports(s, e)) =>
                "a fixed square number needs an integer a from 1 to 10, and b = 2",
            QuestionForms.Power when !(a is int p && b is int e && PowerFigure.PowerSupports(p, e)) =>
                "a fixed power needs integers a from 2 to 10 and b from 2 to 6, with a^b at most 1000",
            QuestionForms.SquareRoot when !(a is int n && b is int e && PowerFigure.RootSupports(n, e)) =>
                "a fixed square root needs an integer a that is the square of 1 to 10, and b = 2",
            QuestionForms.Hypotenuse when !(a is int p && b is int q && RightTriangle.Hypotenuse(p, q) is not null) =>
                "a fixed hypotenuse needs short sides a and b from 3 to 30 whose hypotenuse is a whole number of at most 30",
            QuestionForms.Leg when !(a is int p && b is int q && RightTriangle.Leg(p, q) is not null) =>
                "a fixed short side needs a short side a of at least 3 and a hypotenuse b of at most 30 whose other short side is a whole number of at least 3",
            QuestionForms.GroupsOf when !(a is int g && b is int n && Multiplication.GroupsSupports(g, n)) =>
                "fixed equal groups need a from 2 to 5 groups of b from 1 to 6",
            QuestionForms.Times when !(a is int p && b is int q && Multiplication.TimesSupports(p, q)) =>
                "a fixed product needs integers a and b from 1 to 10",
            QuestionForms.Quotient when !(a is int p && b is int q && Multiplication.QuotientSupports(p, q)) =>
                "a fixed division needs a divisor b from 2 to 10 and a number a that is b times a whole number from 1 to 10",
            QuestionForms.SignedProduct when !(a is int p && b is int q && SignedArithmetic.ProductSupports(p, q)) =>
                "a fixed product with negative numbers needs integers a and b from −10 to 10, other than 0, at least one of them negative",
            QuestionForms.SignedQuotient when !(a is int p && b is int q && SignedArithmetic.QuotientSupports(p, q)) =>
                "a fixed division with negative numbers needs a divisor b from 2 to 10 away from 0, a number a that is b times a whole number from −10 to 10 other than 0, and a negative number",
            QuestionForms.SignedEquation when !(a is int p && b is int q && c is int r && SignedEquation.Supports(p, r, q)) =>
                "a fixed equation ax + c = b with negative numbers needs a from −10 to 10 other than 0, c from −20 to 20, a whole answer x from −10 to 10 other than 0, something to undo, and a negative number in the equation or its answer",
            QuestionForms.PlusTimes or QuestionForms.MinusTimes or QuestionForms.BracketsTimes when !(a is int p && b is int q && c is int r && OrderOfOperations.Supports(form, p, q, r)) =>
                "a fixed question on the order of operations needs a from 1 to 50, b from 1 to 10, and c from 2 to 10; for a − b · c, a of at least b · c; and for (a + b) · c, a + b of at most 10",
            QuestionForms.CommonFactor when !(a is int p && b is int q && CommonFactors.Supports(form, p, q)) =>
                "a fixed greatest common factor needs a and b with 2 ≤ a < b ≤ 60 and a common factor other than 1",
            QuestionForms.CommonMultiple when !(a is int p && b is int q && CommonFactors.Supports(form, p, q)) =>
                "a fixed least common multiple needs a and b with 2 ≤ a < b ≤ 12",
            QuestionForms.TimeUnit when !(a is int p && b is int q && c is int r && TimeUnits.Supports(p, q, r)) =>
                "a fixed question on units of time needs units b and c of 1, 60, 3600, or 86400 seconds, next to each other, and a time a that is whole in both, from 2 to 100 in the larger",
            QuestionForms.CuboidVolume when !(a is int s && b is int t && c is int u && Cuboid.Supports(s, t, u)) =>
                "a fixed question on a box's volume needs a length a, a width b, and a height c from 1 to 10 cm, more than one cube in all",
            QuestionForms.BoxHeight when !(a is int v && b is int l && c is int w && BoxHeight.Supports(v, l, w)) =>
                "a fixed question on a box's height needs a volume a and a bottom b by c from 1 to 10 cm that leave a whole height from 2 to 10, unlike b, c, and b · c",
            QuestionForms.MeanMissing when !(a is int m && b is int p && c is int q && MeanMissing.Supports(m, p, q)) =>
                "a fixed question on the missing number from the mean needs a mean a and two numbers b and c from 1 to 100 that leave a third from 1 to 100, unlike a, b, c, and b + c",
            QuestionForms.AreaSide when !(a is int p && b is int q && AreaSide.Supports(p, q)) =>
                "a fixed question on a side from the area needs an area a and a side b from 1 to 12 that leave another whole side from 1 to 12, unlike b",
            QuestionForms.PerimeterSide when !(a is int p && b is int q && PerimeterSide.Supports(p, q)) =>
                "a fixed question on a side from the perimeter needs an even perimeter a and a side b from 1 to 25 that leave another side from 1 to 25, unlike b",
            QuestionForms.Discount when !(a is int p && b is int q && Discount.Supports(p, q)) =>
                "a fixed question on a price cut by a percent needs a price a in tens of kroner from 10 to 1000 and a percent b in tens from 10 to 90, or 25 or 75, that cuts a whole number of kroner",
            QuestionForms.CutPercent when !(a is int p && b is int q && CutPercent.Supports(p, q)) =>
                "a fixed question on the percentage a price is cut by needs prices that are multiples of 10, an old price a from 20 to 1000 and a new price b from 10 below it, whose cut is a whole percent of a with at most 25 parts in lowest terms, unlike a, b, the cut, the fraction's numbers, one part's percent, and 100",
            QuestionForms.RisePercent when !(a is int p && b is int q && RisePercent.Supports(p, q)) =>
                "a fixed question on the percentage a price is raised by needs prices that are multiples of 10, an old price a from 20 and a new price b from 10 above it to below 2a and at most 1000, whose rise is a whole percent of a with at most 25 parts in lowest terms, unlike a, b, the rise, the fraction's numbers, one part's percent, and 100",
            QuestionForms.PercentWhole when !(a is int p && b is int q && PercentWhole.Supports(p, q)) =>
                "a fixed question on the whole from a percent needs a percent b from 1 to 99 with at most 25 parts in lowest terms and a part a from 2 that makes a whole number of pupils up to 400, unlike a, b, the fraction's numbers, one part, and 100",
            QuestionForms.FindPercent when !(a is int p && b is int q && FindPercent.Supports(p, q)) =>
                "a fixed question on finding the percent needs a whole b from 3 to 400 and a part a from 2 below it that is a whole percent of it, with at most 25 parts in lowest terms and a percent unlike a, b, and the fraction's numbers",
            QuestionForms.Probability when !(a is int p && b is int q && Probability.Supports(p, q)) =>
                "a fixed question on the probability of a draw needs a red and b blue balls, at least 2 of each and at most 20 together",
            QuestionForms.Markup when !(a is int p && b is int q && Markup.Supports(p, q)) =>
                "a fixed question on a price raised by a percent needs a price a in tens of kroner from 10 to 1000 and a percent b in tens from 10 to 100, or 25 or 75, that raise it by whole kroner to a price unlike b and 100",
            QuestionForms.Distance when !(a is int p && b is int q && Distance.Supports(p, q)) =>
                "a fixed question on the distance from a speed and a time needs a speed a in fives of km/h from 20 to 120 and a time b of 2 to 6 whole hours",
            QuestionForms.Slope when !(a is int p && b is int q && c is int r && d is int s && Slope.Supports(p, q, r, s)) =>
                "a fixed question on the slope of a line through two points needs points (a, b) and (c, d) on the grid from 0 to 10, with c 2 to 5 more than a, and a whole slope from -5 to 5, not 0, that is none of a, b, c, d, and c - a",
            QuestionForms.Intercept when !(a is int p && b is int q && c is int r && d is int s && Intercept.Supports(p, q, r, s)) =>
                "a fixed question on where a line crosses the y axis needs points (a, b) and (c, d) on the grid from 0 to 10, with a at least 1 and c 2 to 5 more than a, a whole slope from -5 to 5, not 0, and a whole intercept from 1 to 10 that is none of a, b, c, d, c - a, d - b, and the slope",
            QuestionForms.DataRange when !(a is int p && b is int q && c is int r && d is int s && DataRange.Supports(p, q, r, s)) =>
                "a fixed question on the range needs four different whole numbers a, b, c, and d from -20 to 100 whose range, the largest less the smallest, is none of them",
            QuestionForms.NumberSequence when !(a is int p && b is int q && c is int r && d is int s && NumberSequence.Supports(p, q, r, s)) =>
                "a fixed question on a sequence needs three terms a, b, and c that change by the same 2 to 10 each time, and d, the number of the term asked for, from 5 to 20, whose value is above 3 and unlike d, d - 1, the change, and the change times d - 1 or d",
            QuestionForms.Median when !(a is int p && b is int q && c is int r && d is int s && Median.Supports(p, q, r, s)) =>
                "a fixed question on the median needs four different whole numbers a, b, c, and d from -20 to 100 whose median, midway between the two in the middle, is whole, not 0, and not their mean",
            QuestionForms.RatioShare when !(a is int r && b is int s && c is int w && RatioShare.Supports(r, s, w)) =>
                "a fixed question on sharing in a ratio needs different numbers a and b from 1 to 7 with no common factor and a whole c that a + b divides into 1 to 50 kr a part",
            QuestionForms.UnitRate when !(a is int n && b is int p && c is int m && UnitRate.Supports(n, p, m)) =>
                "a fixed question on going through one needs a number a from 2 to 10, a price b that a divides into 1 to 50 kr each, and a number c from 2 to 12 other than a",
            QuestionForms.TriangleArea when !(a is int g && b is int h && TriangleArea.Supports(g, h)) =>
                "a fixed question on a triangle's area needs a base a from 2 to 12 cm and a height b from 2 to 10 cm whose product is even",
            QuestionForms.ParallelogramArea when !(a is int g && b is int h && ParallelogramArea.Supports(g, h)) =>
                "a fixed question on a parallelogram's area needs a base a from 2 to 12 cm and a height b from 2 to 10 cm",
            QuestionForms.CircleArea when !(a is int length && b is int given && CircleArea.Supports(length, given)) =>
                "a fixed question on the area of a circle needs an even diameter a, with b 1, from 6 to 30 cm and not 20, or a radius a, with b 2, from 3 to 19 cm and not 10",
            QuestionForms.CircleDiameter when !(a is int around && b is int asked && CircleMeasure.Supports(around, asked)) =>
                "a fixed question on the diameter or the radius of a circle from its circumference needs a circumference a, in hundredths of a centimetre, of 3.14 times a whole diameter from 3 to 30 cm, with b 1 for the diameter, or b 2 for the radius of an even one from 6",
            QuestionForms.CylinderVolume when !(a is int across && b is int high && c is int given && Cylinder.Supports(across, high, given)) =>
                "a fixed question on the volume of a cylinder needs a radius a from 3 to 9 cm with c 2, or an even diameter a from 6 to 18 cm with c 1, and a height b from 2 to 20 cm that is not the radius, half of it, or 10",
            QuestionForms.TravelTime when !(a is int far && b is int fast && TravelTime.Supports(far, fast)) =>
                "a fixed question on the time from a distance and a speed needs a speed b in fives of km/h from 25 to 120, and a distance a in km that takes from 2 to 6 whole hours at that speed, or half an hour more than 2 to 5",
            QuestionForms.TravelSpeed when !(a is int road && b is int lasted && TravelSpeed.Supports(road, lasted)) =>
                "a fixed question on the speed from a distance and a time needs a distance a in km and a time b in half hours, from 4 to 12, that give a speed in fives of km/h from 25 to 120",
            QuestionForms.MapScale when !(a is int length && b is int scale && c is int wanted && MapScale.Supports(length, scale, wanted)) =>
                "a fixed question on a length from the scale of a map or a drawing needs a scale 1 : b with b 200, 500, 20000, 25000, 50000, 200000, or 500000, and a length of 3, 6, 7, 8, 9, 11, or 12 cm on paper: a is that length with c 1, and the real length in metres with c 2",
            QuestionForms.SimpleInterest when !(a is int amount && b is int rate && c is int time && SimpleInterest.Supports(amount, rate, time)) =>
                "a fixed question on the interest on an amount needs an amount a of 700, 800, 900, 1200, 1500, 2000, 2500, 3000, 4000, 5000, or 6000 kr, a yearly rate b from 2 to 8, and a time c in months: 24, 36, 48, or 60; or, from 1200 kr, 3, 4, 6, 8, or 9, with b times c not 12 and an interest in whole kroner",
            QuestionForms.Combinations when !(a is int first && b is int second && c is int third && Combinations.Supports(first, second, third)) =>
                "a fixed question on the number of combinations needs two numbers a and b from 2 to 9, not both 2, with c 1; or a and b from 2 to 6 and c from 2 to 4 where no usual slip gives the answer or the number of another slip",
            QuestionForms.PowerRule when !(a is int root && b is int first && c is int second && PowerRule.Supports(root, first, second)) =>
                "a fixed question on the exponent when powers are multiplied or divided needs a base a from 2 to 10, an exponent b from 2 to 9, and c from 2 to 9 to multiply or from -7 to -2 to divide, with an answer of at least 2 that is not the base, a power below a billion, and no usual slip that gives the answer or the number of another slip",
            QuestionForms.StandardForm when !(a is int tenths && b is int exponent && c is int sought && StandardForm.Supports(tenths, exponent, sought)) =>
                "a fixed question on a number in standard form needs a number of tenths a from 11 to 99, an exponent b from 3 to 8 or from -5 to -3, and c, 1 to write the number out, with b from 3 to 6, or 2 to find the exponent, when it is not the number in front",
            QuestionForms.LikeTerms when !(a is int first && b is int constant && c is int last && LikeTerms.Supports(first, constant, last)) =>
                "a fixed question on the number before x when like terms are collected needs numbers a from 2 to 10 and c from 2 to 9 or from -10 to -2 before x, and a number b from 1 to 9, with an answer that is not b, not from -1 to 1, and not given by a usual slip, and no two slips that give the same number",
            QuestionForms.ExpandBrackets when !(a is int factor && b is int coefficient && c is int inside && ExpandBrackets.Supports(factor, coefficient, inside)) =>
                "a fixed question on the number without x when brackets are expanded needs a number a from 2 to 9 or from -5 to -2 before the brackets, and in them a number b from 1 to 5 before x and a number c from 2 to 9 or from -9 to -2, with an answer that no usual slip gives, and no two slips that give the same number",
            QuestionForms.FactorOut when !(a is int beforeX && b is int withoutX && FactorOut.Supports(beforeX, withoutX)) =>
                "a fixed question on the largest number that can be taken outside brackets needs a number a before x and a number b without it, negative when it is subtracted, both up to 60, with a greatest common factor from 2 to 9 that leaves two numbers from 2 to 9 in the brackets, and that is not what the two numbers come to together",
            QuestionForms.GrowthFactor when !(a is int percent && b is int direction && GrowthFactor.Supports(percent, direction)) =>
                "a fixed question on the growth factor of a change in percent needs a percent a from 1 to 99 and a direction b, 1 up or 2 down, and not 50 percent down",
            QuestionForms.RepeatedGrowth when !(a is int amount && b is int rate && c is int count && RepeatedGrowth.Supports(amount, rate, count)) =>
                "a fixed question on an amount after several years of growth needs an amount a of 2000 to 20000 in whole thousands that grows by b percent, 2, 3, 4, 5, 6, 8, 10, 15, or 20, or of 100000 to 400000 in whole ten thousands that falls, with b -5, -10, -15, or -20, for c years, 2 or 3, and with whole kroner after every year",
            QuestionForms.EquationPair when !(a is int first && b is int second && c is int total && d is int secondTotal && EquationPair.Supports(first, second, total, secondTotal)) =>
                "a fixed question on x in two equations with two unknowns needs numbers a from 1 to 5 and b from -4 to 4 before x, not 0 and at least 2 apart, and totals c and d that give two different whole numbers x and y from 1 to 12, with x not a - b, and with no slip that gives the answer or the number of another slip",
            QuestionForms.TakeAway when !(a is int first && b is int second && TakeAway.Supports(first, second)) =>
                "a fixed question on subtraction within 20 needs a first number a from 2 to 20 and a number b from 1 to 9 to take away, with at least 1 left",
            QuestionForms.TwoDigitSum when !(a is int first && b is int second && TwoDigitSum.Supports(first, second)) =>
                "a fixed question on adding two-digit numbers needs two numbers a and b from 11 to 89, neither of them whole tens",
            QuestionForms.TwoDigitDifference when !(a is int first && b is int second && TwoDigitDifference.Supports(first, second)) =>
                "a fixed question on subtracting two-digit numbers needs a first number a up to 140 and a number b from 11 to 89, not whole tens, to take away, with at least 1 left",
            QuestionForms.TwoDigitProduct when !(a is int first && b is int second && TwoDigitProduct.Supports(first, second)) =>
                "a fixed question on multiplying two-digit numbers needs a number a from 11 to 99, not whole tens, and a number b from 2 to 9",
            QuestionForms.DivisionRemainder when !(a is int whole && b is int by && DivisionRemainder.Supports(whole, by)) =>
                "a fixed question on division with a remainder needs a number a up to 99 and a number b from 2 to 9 that goes into a at least twice, with a remainder that is not also the number of times",
            QuestionForms.TwoDigitQuotient when !(a is int whole && b is int by && TwoDigitQuotient.Supports(whole, by)) =>
                "a fixed question on dividing larger numbers needs a number a up to 999 and a number b from 2 to 9 that goes into it from 11 to 99 times, and not a whole number of tens",
            QuestionForms.SimilarTriangles when !(a is int side && b is int other && c is int match && SimilarTriangles.Supports(side, other, match)) =>
                "a fixed question on sides of similar triangles needs sides a and b of one triangle and the side c of the other that matches a, where the smaller triangle has two different sides from 2 to 20 cm, the other has sides 1.5, 2, 3, 4, or 5 times as long and at most 60 cm, or the first is 2, 3, 4, or 5 times as large, and b, c, and the answer are different, and the answer is neither a nor the number of times",
            QuestionForms.LongProduct when !(a is int first && b is int second && LongProduct.Supports(first, second)) =>
                "a fixed question on multiplying two two-digit numbers needs two numbers a and b from 11 to 99 that are not whole tens",
            QuestionForms.ExpectedCount when !(a is int red && b is int blue && c is int draws && ExpectedCount.Supports(red, blue, draws)) =>
                "a fixed question on expected numbers needs different numbers a of red and b of blue balls, at least 2 of each and at most 20 in all, and a number c of draws, 20 to 300 in tens, that is at least twice the number of balls and can be divided by it",
            QuestionForms.PolygonAngles when !(a is int sides && b is int known && PolygonAngles.Supports(sides, known)) =>
                "a fixed question on the angles of a polygon needs 4 to 12 sides a, with b 0; 5, 6, 8, 9, 10, or 12 sides with b 1; or 4 to 8 sides and in b what every angle but the last makes together, in fives, that leaves a last angle from 40 to 170 degrees that is not the mean of them all",
            QuestionForms.SpeedUnit when !(a is int speed && b is int direction && SpeedUnit.Supports(speed, direction)) =>
                "a fixed question on a speed in another unit needs a whole number a from 2 to 50 of metres per second with b 1, or a multiple of 9 from 9 to 144 of kilometres per hour with b 2",
            QuestionForms.LineZero when !(a is int lineSlope && b is int lineConstant && LineZero.Supports(lineSlope, lineConstant)) =>
                "a fixed question on where a line crosses the x-axis needs a slope a from 2 to 6 or from -6 to -2, and a constant b from -40 to 40 that is a times a whole number from 2 to 9 or from -9 to -2, not as large as a itself",
            QuestionForms.AreaUnit when !(a is int area && b is int areaFrom && c is int areaTo && AreaUnits.Supports(area, areaFrom, areaTo)) =>
                "a fixed question on an area in another unit needs an area a in the unit b, written in the unit c, each unit given by its side in millimetres, 1, 10, 100, or 1000, one or two steps apart, and from 2 to 20 of the larger unit, not 10",
            QuestionForms.PyramidVolume when !(a is int baseLong && b is int baseWide && c is int apexHigh && Pyramid.Supports(baseLong, baseWide, apexHigh)) =>
                "a fixed question on the volume of a pyramid needs a pyramid on a rectangle a long and b wide, from 2 to 10 cm with b no longer than a, and c high, from 4 to 12 cm, where 3 divides a · b · c and the volume is not the sum of the three lengths",
            QuestionForms.CircleCircumference when !(a is int length && b is int given && CircleCircumference.Supports(length, given)) =>
                "a fixed question on the circumference of a circle needs a diameter a, with b 1, from 3 to 30 cm and not 4 or 8, or a radius a, with b 2, from 3 to 15 cm",
            QuestionForms.TrapezoidArea when !(a is int bottom && b is int top && c is int high && TrapezoidArea.Supports(bottom, top, high)) =>
                "a fixed question on a trapezoid's area needs a bottom a from 3 to 12 cm, a shorter top b, and a height c from 2 to 10 cm, with (a + b) · c even and an area that is none of a, b, c, a + b, or where the top starts",
            QuestionForms.Substitution when !(a is int coefficient && b is int constant && c is int value && Substitution.Supports(coefficient, constant, value)) =>
                "a fixed question on putting a number in an expression needs a coefficient a from 2 to 10, a constant b from 1 to 50, and a value c of x from 2 to 10",
            QuestionForms.CuboidSurface when !(a is int s && b is int t && c is int u && CuboidSurface.Supports(s, t, u)) =>
                "a fixed question on a box's surface area needs a length a, a width b, and a height c from 1 to 10 cm, more than one cube in all",
            QuestionForms.Mean when !(a is int s && b is int t && c is int u && Mean.Supports(s, t, u)) =>
                "a fixed question on the mean needs three numbers a, b, and c from 1 to 1000, not all the same, whose sum 3 divides",
            QuestionForms.MissingAngle when !(a is int s && b is int t && c is int u && Angles.Supports(s, t, u)) =>
                "a fixed question on angles needs a figure c of 0 (a line), 1 (a triangle), or 2 (a point), an angle a, and an angle b of 0 on a line, every angle, the missing one too, at least 30°",
            QuestionForms.MassUnit when !(a is int s && b is int t && c is int u && MassUnits.Supports(s, t, u)) =>
                "a fixed question on units of mass needs units b and c of 1, 100, 1000, or 1000000 grams, 10, 100, or 1000 apart, and a mass a that is whole in both, from 2 to 1000 in the larger",
            QuestionForms.VolumeUnit when !(a is int s && b is int t && c is int u && VolumeUnits.Supports(s, t, u)) =>
                "a fixed question on units of volume needs units b and c of 1, 10, 100, or 1000 millilitres, and a volume a that is whole in both, from 2 to 1000 in the larger",
            QuestionForms.LengthUnit when !(a is int p && b is int q && c is int r && LengthUnits.Supports(p, q, r)) =>
                "a fixed question on units of length needs units b and c of 1, 10, 100, 1000, or 1000000 millimetres, 10, 100, or 1000 apart, and a length a that is whole in both, from 2 to 1000 in the larger",
            QuestionForms.PlaceValue when !(a is int p && b is int q && PlaceValue.Supports(p, q) && c == PlaceValue.Digit(p, q)) =>
                "a fixed place value question needs a place b of 10, 100, or 1000, a number a from b to 9999 whose digit in that place is not 0 and stands once in it, and that digit as c",
            QuestionForms.Round when !(a is int p && b is int q && Rounding.Supports(p, q)) =>
                "a fixed rounding needs a place b of 10 or 100 and a number a from b + 1 to 999 that is no multiple of b",
            QuestionForms.UnlikeFractionSum when !(a is int p && b is int q && c is int r && d is int s && UnlikeFractions.Supports(p, q, r, s, difference: false)) =>
                "a fixed a/b + c/d needs proper fractions in lowest terms with different denominators from 2 to 12, a common denominator of at most 12, and a sum of at most 1",
            QuestionForms.FractionQuotient when !(a is int p && b is int q && c is int r && d is int s && FractionQuotient.Supports(p, q, r, s)) =>
                "a fixed question on a fraction divided by a fraction needs two different proper fractions a/b and c/d in lowest terms with denominators from 2 to 8, a common denominator of at most 24, and an answer the working does not show before its last step",
            QuestionForms.MixedFraction when !(a is int wholes && b is int over && c is int parts && MixedFraction.Supports(wholes, over, parts)) =>
                "a fixed question on a mixed number as a fraction needs a from 1 to 5, c from 2 to 10, and b below c with no common factor with c",
            QuestionForms.FractionTimes when !(a is int times && b is int each && c is int cut && FractionTimes.Supports(times, each, cut)) =>
                "a fixed question on a whole number times a fraction needs a from 2 to 6, c from 2 to 10, b below c with no common factor with c, a not a multiple of c, and not both a and b equal to 2",
            QuestionForms.WholeByFraction when !(a is int whole && b is int over && c is int under && WholeByFraction.Supports(whole, over, under)) =>
                "a fixed question on a whole number divided by a fraction needs a from 2 to 10, c from 2 to 10, b below c with no common factor with c, a and b not equal, and a times c at most 40",
            QuestionForms.FractionShare when !(a is int shaded && b is int columns && c is int among && FractionShare.Supports(shaded, columns, among)) =>
                "a fixed question on a fraction divided by a whole number needs b from 2 to 10, c from 2 to 5, a below b with no common factor with b, not both a equal to 4 and c equal to 2, and not both b and c equal to 2",
            QuestionForms.SimplifyFraction when !(a is int given && b is int whole && SimplifyFraction.Supports(given, whole)) =>
                "a fixed question on a fraction in lowest terms needs b up to 36, and a below b with a greatest common factor from 2 to 12",
            QuestionForms.FractionMixed when !(a is int allParts && b is int inOne && FractionMixed.Supports(allParts, inOne)) =>
                "a fixed question on a fraction as a mixed number needs b from 2 to 10, and a from b + 1 to 6b - 1 with no common factor with b",
            QuestionForms.DecimalFraction when !(a is int p && b is int q && DecimalFraction.Supports(p, q)) =>
                "a fixed question on a decimal as a fraction needs b to be 10 or 100, and a below 3 · b and not a multiple of 10",
            QuestionForms.FractionDecimal when !(a is int p && b is int q && FractionDecimal.Supports(p, q)) =>
                "a fixed question on a fraction as a decimal needs b to be 2, 4, 5, 10, 20, 25, or 50, and a below 3 · b and not a multiple of b",
            QuestionForms.DecimalRound when !(a is int p && b is int q && DecimalRounding.Supports(p, q)) =>
                "a fixed question on rounding a decimal needs a and b in hundredths: b to be 10, a tenth, or 100, a whole number, and a number a above b, with at most three digits and a decimal to round away",
            QuestionForms.PlaceQuotient when !(a is int p && b is int q && PlaceQuotient.Supports(p, q)) =>
                "a fixed question on dividing by 10 or 100 needs a and b in hundredths: a number a of at most three digits, whole or with one decimal, whose last digit is not a zero, and b to be 1000 or 10000, which is 10 or 100, but only 10 when a has a decimal",
            QuestionForms.DecimalShift when !(a is int p && b is int q && DecimalShift.Supports(p, q)) =>
                "a fixed question on a decimal times 10 or 100 needs a in hundredths, from 1 to 999 and not a whole number, and b to be 1000 or 10000, which is 10 or 100",
            QuestionForms.DecimalQuotient when !(a is int p && b is int q && DecimalQuotient.Supports(p, q)) =>
                "a fixed question on dividing decimals needs two numbers a and b in hundredths, both tens, a from 40 to 990 and b from 20 to 900 but not 100, that divide evenly into tenths when b is whole and a is not, or into a whole number of times when b has tenths, at least 2 of either, and an answer that is neither the number of tenths in b nor a − b",
            QuestionForms.DecimalProduct when !(a is int p && b is int q && DecimalProduct.Supports(p, q)) =>
                "a fixed question on multiplying decimals needs two numbers a and b in hundredths, both tens from 20 to 500, a not a whole number, b not 1, and a product that is not also their sum",
            QuestionForms.DecimalDifference when !(a is int p && b is int q && DecimalDifference.Supports(p, q)) =>
                "a fixed question on subtracting decimals needs two numbers a and b in hundredths, from 1 to 998, neither a whole number, with a greater than b and not twice as great",
            QuestionForms.DecimalSum when !(a is int p && b is int q && DecimalSum.Supports(p, q)) =>
                "a fixed question on adding decimals needs two numbers a and b in hundredths, from 1 to 998, neither a whole number, with a sum of at most 999",
            QuestionForms.FractionProduct when !(a is int p && b is int q && c is int r && d is int s && FractionProduct.Supports(p, q, r, s)) =>
                "a fixed question on a fraction times a fraction needs two proper fractions a/b and c/d in lowest terms with denominators from 2 to 8, not both 2",
            QuestionForms.UnlikeFractionDifference when !(a is int p && b is int q && c is int r && d is int s && UnlikeFractions.Supports(p, q, r, s, difference: true)) =>
                "a fixed a/b − c/d needs proper fractions in lowest terms with different denominators from 2 to 12, a common denominator of at most 12, and a difference above 0",
            _ => null,
        };
    }

    private static void CheckReferences(
        Dictionary<string, ExerciseDefinition> definitions,
        Dictionary<string, string> definitionFiles,
        Dictionary<string, GeneratorEntry> generators,
        Dictionary<string, ValidatorEntry> validators,
        Dictionary<string, RepresentationEntry> representations,
        Dictionary<string, MisconceptionCodeEntry> codes)
    {
        foreach (var definition in definitions.Values)
        {
            var path = definitionFiles[definition.Key];
            if (!validators.TryGetValue(definition.Validator.Key, out var validator))
            {
                throw new ContentLoadException(path, $"validator {definition.Validator.Key} is not registered");
            }

            // A fixed ax = b must have both numbers and a whole-number x, or the validator could not judge it (PR 64 and 65 reviews).
            if (definition.IsFixed
                && validator.Form == QuestionForms.UnknownFactor
                && definition.Instance?.Prompt is { } prompt)
            {
                if (!prompt.TryGetValue("a", out var a) || !prompt.TryGetValue("b", out var b))
                {
                    throw new ContentLoadException(path, "a fixed ax = b needs integers a and b");
                }

                if (a <= 0 || b <= 0 || b % a != 0)
                {
                    throw new ContentLoadException(path, $"{a}x = {b} has no whole-number solution; a must be greater than 0 and b a multiple of a");
                }
            }

            // The same for a fixed ax + c = b, whose x must be a whole number of at least 1 (specs/011 FR-004).
            if (definition.IsFixed
                && validator.Form == QuestionForms.TwoStep
                && definition.Instance?.Prompt is { } twoStep
                && (!twoStep.TryGetValue("a", out var ta) || !twoStep.TryGetValue("b", out var tb) || !twoStep.TryGetValue("c", out var tc)
                    || ta <= 0 || tb - tc <= 0 || (tb - tc) % ta != 0))
            {
                throw new ContentLoadException(path, "a fixed ax + c = b needs integers a, b, and c with a greater than 0 and b − c a positive multiple of a");
            }

            // And for a fixed ax + c = dx + b, whose x = (b − c) / (a − d) must be a whole number of at least 1 (specs/012 FR-004).
            if (definition.IsFixed
                && validator.Form == QuestionForms.BothSides
                && definition.Instance?.Prompt is { } bothSides
                && (!bothSides.TryGetValue("a", out var ba) || !bothSides.TryGetValue("b", out var bb) || !bothSides.TryGetValue("c", out var bc) || !bothSides.TryGetValue("d", out var bd)
                    || bd <= 0 || ba - bd <= 0 || bb - bc <= 0 || (bb - bc) % (ba - bd) != 0))
            {
                throw new ContentLoadException(path, "a fixed ax + c = dx + b needs integers a, b, c, and d with d and a − d greater than 0 and b − c a positive multiple of a − d");
            }

            // And for a fixed a + ? = b, whose missing part b − a must be a whole number of at least 0 (specs/014 FR-001).
            if (definition.IsFixed
                && validator.Form == QuestionForms.MissingPart
                && definition.Instance?.Prompt is { } missing
                && (!missing.TryGetValue("a", out var ma) || !missing.TryGetValue("b", out var mb) || ma < 0 || mb < ma))
            {
                throw new ContentLoadException(path, "a fixed a + ? = b needs integers a and b with a at least 0 and b at least a");
            }

            // A fixed a + b or a − b with numbers that may be negative needs both numbers (specs/015).
            if (definition.IsFixed
                && validator.Form is QuestionForms.IntegerSum or QuestionForms.IntegerDifference
                && definition.Instance?.Prompt is { } integers
                && (!integers.ContainsKey("a") || !integers.TryGetValue("b", out var ib) || ib == 0))
            {
                throw new ContentLoadException(path, "a fixed a + b or a − b needs integers a and b with b not 0");
            }

            // A fixed fraction question needs its numbers, and an answer the question can have (specs/016 FR-001).
            if (definition.IsFixed && definition.Instance?.Prompt is { } fraction && FractionProblem(validator.Form, fraction) is { } wrong)
            {
                throw new ContentLoadException(path, wrong);
            }

            if (definition.Generator is not null && !generators.ContainsKey(definition.Generator.Key))
            {
                throw new ContentLoadException(path, $"generator {definition.Generator.Key} is not registered");
            }

            foreach (var name in definition.Representations.Help.Concat(definition.Representations.Explanation))
            {
                if (!representations.TryGetValue(name, out var representation))
                {
                    throw new ContentLoadException(path, $"representation {name} is not registered");
                }

                // Help for another form would explain another equation and give another x (PR 65 review).
                if (!representation.Forms.Contains(validator.Form, StringComparer.Ordinal))
                {
                    throw new ContentLoadException(path, $"representation {name} draws {string.Join(", ", representation.Forms)} questions, but validator {definition.Validator.Key} judges {validator.Form} questions");
                }
            }

            foreach (var code in definition.MisconceptionCodes)
            {
                if (!codes.ContainsKey(code))
                {
                    throw new ContentLoadException(path, $"misconception code {code} is not registered");
                }
            }
        }
    }
}
