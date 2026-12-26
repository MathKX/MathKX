using System.Text.Json;
using MathKX.Content;
using MathKX.Domain.Content;
using MathKX.Domain.Generators;
using MathKX.Domain.Instances;
using MathKX.Domain.Random;

namespace MathKX.Domain.Tests.Content;

/// <summary>
/// specs/006 contracts/check-content.md "The domain tests": every question of every check in content/ resolves, the
/// questions of a check are distinct, and the pilot resolves to the reviewed operands. The content check runs no
/// generator, so two seeds that give the same question are caught here.
/// </summary>
public sealed class CheckQuestionsTests
{
    private static readonly ContentCatalog Catalog = ContentLoader.Load(RepositoryContent.Root);

    private static InstanceIdentity IdentityOf(CheckQuestion question) =>
        new(question.Definition, question.Version, question.Seed is null ? null : Seed.Parse(question.Seed));

    private static List<Instance> Instances(ContentCatalog catalog, SelfCheck check)
    {
        var resolver = new InstanceResolver(catalog, GeneratorRegistry.Default());
        return check.Questions.Select(q => resolver.Resolve(IdentityOf(q))).ToList();
    }

    private static List<(int A, int B)> Resolve(ContentCatalog catalog, SelfCheck check) =>
        Instances(catalog, check).Select(i => (i.A, i.B)).ToList();

    /// <summary>
    /// The questions of a check that repeat an earlier one: the same definition, version, and numbers. Equations count
    /// their third and fourth numbers too, so 3x + 4 = 13 and 3x + 1 = 13 are different questions (specs/013).
    /// </summary>
    private static List<string> Repeats(ContentCatalog catalog, SelfCheck check)
    {
        var resolved = Instances(catalog, check);
        var first = new Dictionary<(string, int, int, int?, int?), int>();
        var repeats = new List<string>();
        for (var i = 0; i < check.Questions.Count; i++)
        {
            var key = (check.Questions[i].Key, resolved[i].A, resolved[i].B, resolved[i].C, resolved[i].D);
            if (first.TryGetValue(key, out var j))
            {
                repeats.Add($"{check.Key} questions[{i}] is the same question as questions[{j}]: {resolved[i].Prompt}");
            }
            else
            {
                first[key] = i;
            }
        }

        return repeats;
    }

    [Fact]
    public void Every_question_of_every_check_resolves()
    {
        Assert.NotEmpty(Catalog.Checks);
        foreach (var check in Catalog.Checks.Values)
        {
            Assert.Equal(check.Questions.Count, Resolve(Catalog, check).Count);
        }
    }

    [Fact]
    public void The_questions_of_each_check_are_distinct()
    {
        Assert.Empty(Catalog.Checks.Values.SelectMany(check => Repeats(Catalog, check)));
    }

    [Fact]
    public void The_pilot_resolves_to_the_reviewed_operands()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "checks.pilot.json");
        using var fixture = JsonDocument.Parse(File.ReadAllText(path));
        var key = "numbers.addition.check-within-20@1";
        var expected = fixture.RootElement.GetProperty(key).EnumerateArray()
            .Select(e => (e.GetProperty("a").GetInt32(), e.GetProperty("b").GetInt32()))
            .ToList();

        Assert.Equal([(7, 3), (5, 4), (8, 5), (9, 4)], expected);
        Assert.Equal(expected, Resolve(Catalog, Catalog.Checks[key]));
    }

    [Theory]
    [InlineData("algebra.one-step.check@1", "x + 3 = 9", "x + 9 = 14", "4x = 16", "3x = 9")]
    [InlineData("algebra.two-step.check@1", "3x + 3 = 18", "3x + 4 = 13", "2x + 5 = 15", "3x + 1 = 13")]
    [InlineData("algebra.both-sides.check@1", "3x + 5 = x + 11", "4x + 1 = x + 13", "5x + 3 = 2x + 12", "3x + 3 = x + 5")]
    public void The_equation_checks_resolve_to_the_reviewed_questions(string key, params string[] prompts)
    {
        // specs/013 FR-004: none of them is an equation a lesson's explorer or worked example shows on its way to x.
        Assert.Equal(prompts, Instances(Catalog, Catalog.Checks[key]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_number_bonds_check_resolves_to_four_different_bonds()
    {
        // specs/014 FR-005: four parts, so four different number bonds to ten (7 and 3, 4 and 6, 9 and 1, 2 and 8).
        Assert.Equal(["7 + ? = 10", "4 + ? = 10", "9 + ? = 10", "2 + ? = 10"], Instances(Catalog, Catalog.Checks["numbers.number-bonds.check@1"]).Select(i => i.Prompt));
    }

    [Theory]
    [InlineData("numbers.negative-numbers.check@1", "2 − 4", "−5 + 7", "−6 + 3", "−5 − 2")]
    [InlineData("numbers.adding-negative-numbers.check@1", "7 + (−4)", "−3 + (−4)", "1 − (−5)", "−4 − (−2)")]
    public void The_negative_number_checks_resolve_to_the_reviewed_questions(string key, params string[] prompts)
    {
        Assert.Equal(prompts, Instances(Catalog, Catalog.Checks[key]).Select(i => i.Prompt)); // specs/015 FR-006
    }

    [Theory]
    [InlineData("numbers.equal-fractions.check@1", "2/3 = ?/6", "3/4 = ?/12", "6/9 = ?/3", "9/12 = ?/4")]
    [InlineData("numbers.adding-fractions.check@1", "2/7 + 3/7", "1/4 + 3/4", "6/8 − 3/8", "5/6 − 1/6")]
    public void The_fraction_checks_resolve_to_the_reviewed_questions(string key, params string[] prompts)
    {
        Assert.Equal(prompts, Instances(Catalog, Catalog.Checks[key]).Select(i => i.Prompt)); // specs/016 FR-008
    }

    [Fact]
    public void The_fraction_pictures_of_the_first_check_are_the_reviewed_ones()
    {
        Assert.Equal([(3, 8), (5, 7), (4, 5), (6, 8)], Instances(Catalog, Catalog.Checks["numbers.fractions.check@1"]).Select(i => (i.A, i.B)));
    }

    [Theory]
    [InlineData("numbers.fraction-of-a-number.check@1", "1/3 · 24", "1/6 · 42", "2/3 · 9", "5/8 · 24")]
    [InlineData("numbers.percent.check@1", "? %", "? %", "2/5 = ? %", "7/10 = ? %")]
    [InlineData("numbers.percent-of-a-number.check@1", "25 % · 12", "20 % · 45", "30 % · 20", "75 % · 28")]
    public void The_percent_checks_resolve_to_the_reviewed_questions(string key, params string[] prompts)
    {
        Assert.Equal(prompts, Instances(Catalog, Catalog.Checks[key]).Select(i => i.Prompt)); // specs/017 FR-010
    }

    [Theory]
    [InlineData("geometry.perimeter.check@1", "2 · (4 + 5)", "2 · (7 + 3)", "2 · (6 + 4)", "2 · (13 + 5)")]
    [InlineData("geometry.area.check@1", "7 · 5", "3 · 4", "5 · 7", "10 · 6")]
    [InlineData("geometry.area-perimeter.check@1", "7 · 5 − 2 · 1", "6 · 5 − 3 · 4", "2 · (7 + 5)", "2 · (6 + 3)")]
    public void The_shape_checks_resolve_to_the_reviewed_questions(string key, params string[] prompts)
    {
        Assert.Equal(prompts, Instances(Catalog, Catalog.Checks[key]).Select(i => i.Prompt)); // specs/018 FR-009
    }

    [Theory]
    [InlineData("numbers.powers.check@1", "7^2", "6^2", "3^4", "4^4")]
    [InlineData("numbers.square-roots.check@1", "√25", "√9", "√100", "√49")]
    [InlineData("geometry.pythagorean-theorem.check@1", "√(8² + 15²)", "√(15² + 20²)", "√(15² − 12²)", "√(20² − 16²)")]
    public void The_power_and_triangle_checks_resolve_to_the_reviewed_questions(string key, params string[] prompts)
    {
        // specs/019 FR-009: no power or triangle its lesson writes out or steps through; the square explorer can make any square.
        Assert.Equal(prompts, Instances(Catalog, Catalog.Checks[key]).Select(i => i.Prompt));
    }

    [Theory]
    [InlineData("numbers.multiplication.check@1", "3 · 5", "5 · 2", "7 · 4", "6 · 5")]
    [InlineData("numbers.multiplication-tables.check@1", "7 · 8", "6 · 9", "8 · 6", "9 · 7")]
    [InlineData("numbers.division.check@1", "15 : 3", "20 : 4", "63 : 9", "48 : 6")]
    public void The_multiplication_checks_resolve_to_the_reviewed_questions(string key, params string[] prompts)
    {
        // specs/020 FR-009: no product or division its lesson writes out or steps through; the times explorer can make any product.
        Assert.Equal(prompts, Instances(Catalog, Catalog.Checks[key]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_negative_number_check_resolves_to_the_reviewed_questions()
    {
        // specs/021: no product or division its lesson writes out or steps through, nor a row of its lists of products.
        Assert.Equal(["4 · (−7)", "−6 · (−7)", "−36 : 4", "42 : (−6)"], Instances(Catalog, Catalog.Checks["numbers.integer-operations.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_unlike_fractions_check_resolves_to_the_reviewed_questions()
    {
        // specs/022: no sum or difference its lesson writes out or steps through.
        Assert.Equal(["1/2 + 3/8", "1/3 + 1/4", "1/4 + 1/6", "5/6 − 1/4"], Instances(Catalog, Catalog.Checks["numbers.unlike-fractions.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_order_check_resolves_to_the_reviewed_questions()
    {
        // specs/024: no question its lesson works out or steps through.
        Assert.Equal(["5 + 3 · 4", "(2 + 6) · 3", "40 − 6 · 5", "9 + 2 · 7"], Instances(Catalog, Catalog.Checks["numbers.order-of-operations.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_mass_units_check_resolves_to_the_reviewed_questions()
    {
        // specs/031: no mass its lesson steps through, both ways on the ladder, with tonnes, and the step of 10 from hg to kg.
        Assert.Equal(["mass(4, 100, 1)", "mass(6000, 1, 1000)", "mass(5, 1000000, 1000)", "mass(70, 100, 1000)"], Instances(Catalog, Catalog.Checks["geometry.mass-units.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_cuboid_volume_check_resolves_to_the_reviewed_questions()
    {
        // specs/034: no box its lesson steps through, whichever way it stands.
        Assert.Equal(["cuboid(2, 4, 4)", "cuboid(3, 5, 4)", "cuboid(8, 3, 6)", "cuboid(7, 5, 2)"], Instances(Catalog, Catalog.Checks["geometry.cuboid-volume.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_cuboid_surface_area_check_resolves_to_the_reviewed_questions()
    {
        // specs/035: no box its lesson steps through or asks about, whichever way it stands.
        Assert.Equal(["surface(2, 1, 3)", "surface(4, 5, 2)", "surface(6, 4, 5)", "surface(8, 2, 7)"], Instances(Catalog, Catalog.Checks["geometry.cuboid-surface-area.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_triangle_area_check_resolves_to_the_reviewed_questions()
    {
        // specs/036: no triangle its lesson steps through, either way round, and none with the rectangle it halves.
        Assert.Equal(["triangle(4, 3)", "triangle(8, 5)", "triangle(10, 7)", "triangle(12, 9)"], Instances(Catalog, Catalog.Checks["geometry.triangle-area.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_parallelogram_area_check_resolves_to_the_reviewed_questions()
    {
        // specs/049: no parallelogram its lesson steps through or works out, either way round, and none it asks to try.
        Assert.Equal(["parallelogram(5, 3)", "parallelogram(9, 6)", "parallelogram(11, 8)", "parallelogram(12, 5)"], Instances(Catalog, Catalog.Checks["geometry.parallelogram-area.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_trapezoid_area_check_resolves_to_the_reviewed_questions()
    {
        // specs/050: no trapezoid its lesson steps through or works out, none with the same parallelogram, and none it asks to try.
        Assert.Equal(["trapezoid(4, 2, 3)", "trapezoid(9, 5, 6)", "trapezoid(11, 7, 8)", "trapezoid(12, 5, 6)"], Instances(Catalog, Catalog.Checks["geometry.trapezoid-area.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_substitution_check_resolves_to_the_reviewed_questions()
    {
        // specs/051: no expression its lesson steps through or works out, none with the same product and constant, and none it asks to try.
        Assert.Equal(["substitute(4, 7, 3)", "substitute(6, 9, 7)", "substitute(8, 25, 6)", "substitute(9, 40, 10)"], Instances(Catalog, Catalog.Checks["algebra.substitution.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_unit_rate_check_resolves_to_the_reviewed_questions()
    {
        // specs/037: no question its lesson works through or leaves to try.
        Assert.Equal(["rate(4, 12, 6)", "rate(5, 35, 8)", "rate(6, 90, 4)", "rate(8, 200, 3)"], Instances(Catalog, Catalog.Checks["numbers.unit-rate.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_ratio_check_resolves_to_the_reviewed_questions()
    {
        // specs/038: no question its lesson works through or leaves to try.
        Assert.Equal(["ratio(1, 2, 24)", "ratio(3, 4, 56)", "ratio(5, 3, 240)", "ratio(2, 7, 450)"], Instances(Catalog, Catalog.Checks["numbers.ratio.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_discount_check_resolves_to_the_reviewed_questions()
    {
        // specs/039: no question its lesson works through or leaves to try.
        Assert.Equal(["discount(120, 10)", "discount(350, 40)", "discount(750, 20)", "discount(900, 30)"], Instances(Catalog, Catalog.Checks["numbers.discount.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_cut_percent_check_resolves_to_the_reviewed_questions()
    {
        // specs/047: no question its lesson works through or leaves to try.
        Assert.Equal(["cut-percent(200, 140)", "cut-percent(160, 40)", "cut-percent(250, 150)", "cut-percent(800, 520)"], Instances(Catalog, Catalog.Checks["numbers.cut-percent.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_rise_percent_check_resolves_to_the_reviewed_questions()
    {
        // specs/048: no question its lesson works through or leaves to try.
        Assert.Equal(["rise-percent(80, 140)", "rise-percent(300, 390)", "rise-percent(400, 680)", "rise-percent(500, 900)"], Instances(Catalog, Catalog.Checks["numbers.rise-percent.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_whole_from_percent_check_resolves_to_the_reviewed_questions()
    {
        // specs/046: no question its lesson works through or leaves to try.
        Assert.Equal(["percent-whole(6, 20)", "percent-whole(21, 35)", "percent-whole(90, 75)", "percent-whole(66, 60)"], Instances(Catalog, Catalog.Checks["numbers.whole-from-percent.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_find_the_percent_check_resolves_to_the_reviewed_questions()
    {
        // specs/045: no question its lesson works through or leaves to try.
        Assert.Equal(["find-percent(9, 12)", "find-percent(14, 40)", "find-percent(72, 180)", "find-percent(110, 200)"], Instances(Catalog, Catalog.Checks["numbers.find-the-percent.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_probability_check_resolves_to_the_reviewed_questions()
    {
        // specs/057: no question its lesson works through or leaves to try.
        Assert.Equal(["probability(3, 5)", "probability(9, 3)", "probability(5, 15)", "probability(5, 13)"], Instances(Catalog, Catalog.Checks["statistics.probability.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_markup_check_resolves_to_the_reviewed_questions()
    {
        // specs/044: no question its lesson works through or leaves to try.
        Assert.Equal(["markup(120, 10)", "markup(240, 25)", "markup(800, 30)", "markup(650, 40)"], Instances(Catalog, Catalog.Checks["numbers.markup.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_distance_check_resolves_to_the_reviewed_questions()
    {
        // specs/052: no question its lesson works through or leaves to try.
        Assert.Equal(["distance(40, 3)", "distance(55, 4)", "distance(75, 6)", "distance(110, 4)"], Instances(Catalog, Catalog.Checks["numbers.speed-distance.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_slope_check_resolves_to_the_reviewed_questions()
    {
        // specs/053: no question its lesson works through or leaves to try.
        Assert.Equal(["slope(5, 1, 7, 7)", "slope(1, 0, 3, 10)", "slope(3, 10, 7, 2)", "slope(0, 9, 3, 0)"], Instances(Catalog, Catalog.Checks["functions.slope.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_intercept_check_resolves_to_the_reviewed_questions()
    {
        // specs/055: no question its lesson works through or leaves to try.
        Assert.Equal(["intercept(1, 7, 4, 10)", "intercept(1, 9, 4, 6)", "intercept(2, 6, 5, 0)", "intercept(1, 5, 3, 1)"], Instances(Catalog, Catalog.Checks["functions.intercept.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_range_check_resolves_to_the_reviewed_questions()
    {
        // specs/054: no question its lesson works through or leaves to try.
        Assert.Equal(["range(5, 2, 4, 9)", "range(50, 25, 20, 35)", "range(2, 0, 8, -4)", "range(-6, -8, 2, 6)"], Instances(Catalog, Catalog.Checks["statistics.range.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void A_ladder_description_never_solves_its_example()
    {
        // Practice shows it above the question, which may be the example (PR 149 review). An unknown is written ? or x.
        var descriptions = Catalog.Skills.Values.SelectMany(s => s.Ladder ?? []).SelectMany(r => new[] { r.Description.Nb, r.Description.En });
        Assert.DoesNotContain(descriptions, text => text.Contains('=', StringComparison.Ordinal) && !text.Contains('?', StringComparison.Ordinal) && !text.Contains('x', StringComparison.Ordinal));
    }

    [Fact]
    public void The_rounding_decimals_check_resolves_to_the_reviewed_questions()
    {
        // specs/069: one exactly halfway, one down, one up to a whole number, and one that two steps would get wrong.
        Assert.Equal(["round(86.5, 1)", "round(1.84, 0.1)", "round(6.96, 0.1)", "round(6.45, 1)"], Instances(Catalog, Catalog.Checks["numbers.rounding-decimals.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_dividing_by_ten_check_resolves_to_the_reviewed_questions()
    {
        // specs/068: one from each family, and no question its lesson works through or leaves to try.
        Assert.Equal(["45 : 10", "2.5 : 10", "406 : 100", "9 : 100"], Instances(Catalog, Catalog.Checks["numbers.dividing-by-ten.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_decimals_times_ten_check_resolves_to_the_reviewed_questions()
    {
        // specs/067: one from each family, and no question its lesson works through or leaves to try.
        Assert.Equal(["0.9 · 10", "0.25 · 10", "4.06 · 100", "7.1 · 100"], Instances(Catalog, Catalog.Checks["numbers.decimals-times-ten.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_circle_area_check_resolves_to_the_reviewed_questions()
    {
        // specs/077: nothing its lesson works through or leaves to try.
        Assert.Equal(["area(circle, radius 9)", "area(circle, radius 16)", "area(circle, diameter 16)", "area(circle, diameter 28)"], Instances(Catalog, Catalog.Checks["geometry.circle-area.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_circle_diameter_check_resolves_to_the_reviewed_questions()
    {
        // specs/078: nothing its lesson works through or leaves to try.
        Assert.Equal(["diameter(circle, circumference 18.84)", "diameter(circle, circumference 56.52)", "radius(circle, circumference 69.08)", "radius(circle, circumference 62.8)"], Instances(Catalog, Catalog.Checks["geometry.circle-diameter.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_cylinder_volume_check_resolves_to_the_reviewed_questions()
    {
        // specs/079: nothing its lesson works through or leaves to try.
        Assert.Equal(["volume(cylinder, radius 4, height 7)", "volume(cylinder, radius 9, height 4)", "volume(cylinder, diameter 10, height 13)", "volume(cylinder, diameter 8, height 11)"], Instances(Catalog, Catalog.Checks["geometry.cylinder-volume.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_travel_time_check_resolves_to_the_reviewed_questions()
    {
        // specs/080: nothing its lesson works through or leaves to try.
        Assert.Equal(["time(220 km, 55 km/h)", "time(475 km, 95 km/h)", "time(315 km, 90 km/h)", "time(275 km, 110 km/h)"], Instances(Catalog, Catalog.Checks["numbers.travel-time.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_travel_speed_check_resolves_to_the_reviewed_questions()
    {
        // specs/081: nothing its lesson works through or leaves to try.
        Assert.Equal(["speed(175 km, 5 h)", "speed(380 km, 4 h)", "speed(210 km, 3.5 h)", "speed(360 km, 4.5 h)"], Instances(Catalog, Catalog.Checks["numbers.travel-speed.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_map_scale_check_resolves_to_the_reviewed_questions()
    {
        // specs/082: nothing its lesson works through or leaves to try.
        Assert.Equal(["real(paper 8 cm, scale 1:500)", "real(paper 7 cm, scale 1:500000)", "paper(real 18 m, scale 1:200)", "paper(real 40000 m, scale 1:500000)"], Instances(Catalog, Catalog.Checks["numbers.map-scale.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_simple_interest_check_resolves_to_the_reviewed_questions()
    {
        // specs/083: nothing its lesson works through or leaves to try.
        Assert.Equal(["interest(800 kr, 5%, 48 months)", "interest(5000 kr, 7%, 36 months)", "interest(2000 kr, 7%, 9 months)", "interest(3000 kr, 2%, 3 months)"], Instances(Catalog, Catalog.Checks["numbers.simple-interest.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_counting_combinations_check_resolves_to_the_reviewed_questions()
    {
        // specs/084: nothing its lesson works through or leaves to try.
        Assert.Equal(["ways(4 sweaters, 5 trousers)", "ways(5 sweaters, 7 trousers)", "ways(5 sweaters, 4 trousers, 4 hats)", "ways(3 sweaters, 6 trousers, 3 hats)"], Instances(Catalog, Catalog.Checks["statistics.counting-combinations.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_power_rules_check_resolves_to_the_reviewed_questions()
    {
        // specs/085: nothing its lesson works through or leaves to try.
        Assert.Equal(["3^3 · 3^2", "3^7 · 3^3", "8^7 : 8^5", "3^9 : 3^2"], Instances(Catalog, Catalog.Checks["numbers.power-rules.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_standard_form_check_resolves_to_the_reviewed_questions()
    {
        // specs/086: nothing its lesson works through or leaves to try.
        Assert.Equal(["2.8 · 10^4", "9100000 = 9.1 · 10^n", "0.0063 = 6.3 · 10^n", "0.000096 = 9.6 · 10^n"], Instances(Catalog, Catalog.Checks["numbers.standard-form.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_like_terms_check_resolves_to_the_reviewed_questions()
    {
        // specs/087: nothing its lesson works through or leaves to try.
        Assert.Equal(["8x + 9 + 2x = ?x + 9", "9x + 2 - 5x = ?x + 2", "5x + 4 - 8x = ?x + 4", "3x + 5 - 8x = ?x + 5"], Instances(Catalog, Catalog.Checks["algebra.like-terms.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_expanding_brackets_check_resolves_to_the_reviewed_questions()
    {
        // specs/088: nothing its lesson works through or leaves to try.
        Assert.Equal(["3(x + 5)", "9(5x - 9)", "-4(2x + 9)", "-2(4x - 7)"], Instances(Catalog, Catalog.Checks["algebra.expanding-brackets.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_factorizing_check_resolves_to_the_reviewed_questions()
    {
        // specs/089: nothing its lesson works through or leaves to try.
        Assert.Equal(["6x + 8", "42x + 36", "14x + 35", "56x - 24"], Instances(Catalog, Catalog.Checks["algebra.factorizing.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_growth_factors_check_resolves_to_the_reviewed_questions()
    {
        // specs/090: nothing its lesson works through or leaves to try.
        Assert.Equal(["growth(+73%)", "growth(-26%)", "growth(-3%)", "growth(+5%)"], Instances(Catalog, Catalog.Checks["numbers.growth-factors.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_repeated_growth_check_resolves_to_the_reviewed_questions()
    {
        // specs/091: nothing its lesson works through or leaves to try.
        Assert.Equal(["growth(5000 kr, +2%, 2 years)", "growth(3000 kr, +10%, 3 years)", "growth(360000 kr, -10%, 2 years)", "growth(230000 kr, -20%, 3 years)"], Instances(Catalog, Catalog.Checks["numbers.repeated-growth.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_equation_pairs_check_resolves_to_the_reviewed_questions()
    {
        // specs/092: nothing its lesson works through or leaves to try.
        Assert.Equal(["x + y = 9, x - y = 5, x = ?", "3x + y = 38, 2x - y = 17, x = ?", "5x + y = 48, 2x + y = 21, x = ?", "5x + y = 31, 2x + y = 16, x = ?"], Instances(Catalog, Catalog.Checks["algebra.equation-pairs.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_subtraction_within_20_check_resolves_to_the_reviewed_questions()
    {
        // specs/093: nothing its lesson works through or leaves to try.
        Assert.Equal(["6 − 5", "20 − 9", "11 − 4", "14 − 8"], Instances(Catalog, Catalog.Checks["numbers.subtraction-within-20.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_adding_two_digit_numbers_check_resolves_to_the_reviewed_questions()
    {
        // specs/094: nothing its lesson works through or leaves to try.
        Assert.Equal(["12 + 81", "47 + 27", "16 + 55", "48 + 84"], Instances(Catalog, Catalog.Checks["numbers.adding-two-digit-numbers.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_subtracting_two_digit_numbers_check_resolves_to_the_reviewed_questions()
    {
        // specs/095: nothing its lesson works through or leaves to try.
        Assert.Equal(["55 − 32", "85 − 19", "47 − 28", "101 − 24"], Instances(Catalog, Catalog.Checks["numbers.subtracting-two-digit-numbers.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_multiplying_two_digit_numbers_check_resolves_to_the_reviewed_questions()
    {
        // specs/096: nothing its lesson works through or leaves to try.
        Assert.Equal(["12 · 3", "36 · 5", "16 · 6", "76 · 5"], Instances(Catalog, Catalog.Checks["numbers.multiplying-two-digit-numbers.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_division_with_remainder_check_resolves_to_the_reviewed_questions()
    {
        // specs/097: nothing its lesson works through or leaves to try.
        Assert.Equal(["remainder(17, 4)", "remainder(61, 8)", "remainder(66, 7)", "remainder(62, 6)"], Instances(Catalog, Catalog.Checks["numbers.division-with-remainder.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_dividing_larger_numbers_check_resolves_to_the_reviewed_questions()
    {
        // specs/098: nothing its lesson works through or leaves to try.
        Assert.Equal(["46 : 2", "75 : 3", "64 : 4", "228 : 3"], Instances(Catalog, Catalog.Checks["numbers.dividing-larger-numbers.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_similar_triangles_check_resolves_to_the_reviewed_questions()
    {
        // specs/099: nothing its lesson works through or leaves to try.
        Assert.Equal(["similar(9, 11, 27)", "similar(5, 6, 20)", "similar(33, 6, 11)", "similar(16, 18, 24)"], Instances(Catalog, Catalog.Checks["geometry.similar-triangles.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_two_digit_times_two_digit_check_resolves_to_the_reviewed_questions()
    {
        // specs/100: nothing its lesson works through or leaves to try.
        Assert.Equal(["24 · 16", "31 · 15", "38 · 26", "78 · 26"], Instances(Catalog, Catalog.Checks["numbers.two-digit-times-two-digit.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_expected_number_check_resolves_to_the_reviewed_questions()
    {
        // specs/101: nothing its lesson works through or leaves to try.
        Assert.Equal(["expected(2 red, 4 blue, 60 draws)", "expected(4 red, 3 blue, 70 draws)", "expected(4 red, 3 blue, 140 draws)", "expected(12 red, 8 blue, 160 draws)"], Instances(Catalog, Catalog.Checks["statistics.expected-number.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_polygon_angles_check_resolves_to_the_reviewed_questions()
    {
        // specs/102: nothing its lesson works through or leaves to try.
        Assert.Equal(["polygon(9 sides, sum)", "polygon(regular, 12 sides, each)", "polygon(7 sides, last after 805)", "polygon(8 sides, last after 995)"], Instances(Catalog, Catalog.Checks["geometry.polygon-angles.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_speed_units_check_resolves_to_the_reviewed_questions()
    {
        // specs/103: nothing its lesson works through or leaves to try.
        Assert.Equal(["speed(11 m/s in km/h)", "speed(26 m/s in km/h)", "speed(135 km/h in m/s)", "speed(63 km/h in m/s)"], Instances(Catalog, Catalog.Checks["numbers.speed-units.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_line_zero_check_resolves_to_the_reviewed_questions()
    {
        // specs/104: nothing its lesson works through or leaves to try.
        Assert.Equal(["zero(y = 6x - 30)", "zero(y = 2x + 12)", "zero(y = -2x + 14)", "zero(y = -4x - 8)"], Instances(Catalog, Catalog.Checks["functions.line-zero.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_area_units_check_resolves_to_the_reviewed_questions()
    {
        // specs/106: nothing its lesson works through or leaves to try.
        Assert.Equal(["areaunit(5, 100, 10)", "areaunit(1600, 1, 10)", "areaunit(12, 1000, 10)", "areaunit(50000, 10, 1000)"], Instances(Catalog, Catalog.Checks["geometry.area-units.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_pyramid_volume_check_resolves_to_the_reviewed_questions()
    {
        // specs/107: nothing its lesson works through or leaves to try.
        Assert.Equal(["pyramid(6, 6, 9)", "pyramid(8, 6, 9)", "pyramid(9, 5, 7)", "pyramid(8, 3, 8)"], Instances(Catalog, Catalog.Checks["geometry.pyramid-volume.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_circle_circumference_check_resolves_to_the_reviewed_questions()
    {
        // specs/076: no circle its lesson works through or leaves to try.
        Assert.Equal(["circumference(diameter 11)", "circumference(diameter 21)", "circumference(radius 9)", "circumference(radius 13)"], Instances(Catalog, Catalog.Checks["geometry.circle-circumference.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_dividing_whole_numbers_by_fractions_check_resolves_to_the_reviewed_questions()
    {
        // specs/075: no question its lesson works through or leaves to try.
        Assert.Equal(["2 : 1/3 = ?", "6 : 3/4 = ?", "3 : 4/5 = ?", "4 : 5/7 = ?"], Instances(Catalog, Catalog.Checks["numbers.dividing-whole-numbers-by-fractions.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_dividing_fractions_by_whole_numbers_check_resolves_to_the_reviewed_questions()
    {
        // specs/074: no question its lesson works through or leaves to try.
        Assert.Equal(["5/7 : 5 = ?", "1/8 : 4 = ?", "2/3 : 4 = ?", "3/10 : 5 = ?"], Instances(Catalog, Catalog.Checks["numbers.dividing-fractions-by-whole-numbers.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_fractions_times_whole_numbers_check_resolves_to_the_reviewed_questions()
    {
        // specs/073: no question its lesson works through or leaves to try.
        Assert.Equal(["5 · 1/7 = ?", "3 · 5/9 = ?", "2 · 4/9 = ?", "6 · 8/9 = ?"], Instances(Catalog, Catalog.Checks["numbers.fractions-times-whole-numbers.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_simplifying_fractions_check_resolves_to_the_reviewed_questions()
    {
        // specs/072: no question its lesson works through or leaves to try.
        Assert.Equal(["8/18 = ?", "12/30 = ?", "30/35 = ?", "8/24 = ?"], Instances(Catalog, Catalog.Checks["numbers.simplifying-fractions.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_fractions_as_mixed_numbers_check_resolves_to_the_reviewed_questions()
    {
        // specs/071: no question its lesson works through or leaves to try.
        Assert.Equal(["15/8 = ?", "10/3 = ?", "13/6 = ?", "41/7 = ?"], Instances(Catalog, Catalog.Checks["numbers.fractions-as-mixed-numbers.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_mixed_numbers_as_fractions_check_resolves_to_the_reviewed_questions()
    {
        // specs/070: no question its lesson works through or leaves to try.
        Assert.Equal(["1\u00a03/7 = ?", "2\u00a02/5 = ?", "3\u00a02/3 = ?", "4\u00a07/10 = ?"], Instances(Catalog, Catalog.Checks["numbers.mixed-numbers-as-fractions.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_decimals_as_fractions_check_resolves_to_the_reviewed_questions()
    {
        // specs/066: no question its lesson works through or leaves to try; one has a zero in the tenths place, and one is above 1.
        Assert.Equal(["0.5 = ?", "0.25 = ?", "0.06 = ?", "1.3 = ?"], Instances(Catalog, Catalog.Checks["numbers.decimals-as-fractions.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_fractions_as_decimals_check_resolves_to_the_reviewed_questions()
    {
        // specs/065: no question its lesson works through or leaves to try; one is above 1.
        Assert.Equal(["3/5 = ?", "1/4 = ?", "19/25 = ?", "9/5 = ?"], Instances(Catalog, Catalog.Checks["numbers.fractions-as-decimals.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_dividing_decimals_check_resolves_to_the_reviewed_questions()
    {
        // specs/064: no question its lesson works through or leaves to try; one divides a whole number.
        Assert.Equal(["3.6 : 4", "2.4 : 0.8", "2 : 0.2", "7.7 : 1.1"], Instances(Catalog, Catalog.Checks["numbers.dividing-decimals.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_multiplying_decimals_check_resolves_to_the_reviewed_questions()
    {
        // specs/063: no question its lesson works through or leaves to try; one has a zero that can be left out.
        Assert.Equal(["1.8 · 3", "0.3 · 0.8", "0.5 · 0.4", "1.3 · 1.7"], Instances(Catalog, Catalog.Checks["numbers.multiplying-decimals.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_subtracting_decimals_check_resolves_to_the_reviewed_questions()
    {
        // specs/062: no question its lesson works through or leaves to try; three of the four need an exchange, one two.
        Assert.Equal(["1.1 − 0.7", "1.5 − 0.73", "4.34 − 1.6", "3.53 − 1.1"], Instances(Catalog, Catalog.Checks["numbers.subtracting-decimals.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_adding_decimals_check_resolves_to_the_reviewed_questions()
    {
        // specs/061: no question its lesson works through or leaves to try; three of the four carry.
        Assert.Equal(["0.2 + 0.9", "0.6 + 0.45", "2.76 + 2.1", "1.93 + 1.5"], Instances(Catalog, Catalog.Checks["numbers.adding-decimals.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_dividing_fractions_check_resolves_to_the_reviewed_questions()
    {
        // specs/060: no question its lesson works through or leaves to try.
        Assert.Equal(["4/5 : 3/5", "7/8 : 3/4", "3/5 : 2/3", "4/5 : 1/3"], Instances(Catalog, Catalog.Checks["numbers.dividing-fractions.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_multiplying_fractions_check_resolves_to_the_reviewed_questions()
    {
        // specs/059: no question its lesson works through or leaves to try.
        Assert.Equal(["1/4 · 1/6", "1/8 · 4/5", "3/7 · 4/5", "4/5 · 3/4"], Instances(Catalog, Catalog.Checks["numbers.multiplying-fractions.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_sequence_check_resolves_to_the_reviewed_questions()
    {
        // specs/058: no question its lesson works through or leaves to try.
        Assert.Equal(["sequence(5, 8, 11, 7)", "sequence(7, 15, 23, 14)", "sequence(97, 93, 89, 9)", "sequence(89, 84, 79, 8)"], Instances(Catalog, Catalog.Checks["functions.number-sequences.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_median_check_resolves_to_the_reviewed_questions()
    {
        // specs/056: no question its lesson works through or leaves to try.
        Assert.Equal(["median(4, 8, 2, 9)", "median(15, 10, 25, 40)", "median(8, -8, -6, 2)", "median(4, -2, -8, 6)"], Instances(Catalog, Catalog.Checks["statistics.median.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_perimeter_side_check_resolves_to_the_reviewed_questions()
    {
        // specs/040: no question its lesson works through or leaves to try.
        Assert.Equal(["side(18, 4)", "side(34, 7)", "side(70, 12)", "side(82, 25)"], Instances(Catalog, Catalog.Checks["geometry.perimeter-side.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_area_side_check_resolves_to_the_reviewed_questions()
    {
        // specs/041: no question its lesson works through or leaves to try.
        Assert.Equal(["width(15, 3)", "width(56, 8)", "width(72, 9)", "width(132, 11)"], Instances(Catalog, Catalog.Checks["geometry.area-side.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_box_height_check_resolves_to_the_reviewed_questions()
    {
        // specs/042: no question its lesson works through or leaves to try.
        Assert.Equal(["height(36, 3, 3)", "height(120, 6, 4)", "height(504, 9, 7)", "height(180, 10, 6)"], Instances(Catalog, Catalog.Checks["geometry.box-height.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_mean_missing_check_resolves_to_the_reviewed_questions()
    {
        // specs/043: no question its lesson works through or leaves to try.
        Assert.Equal(["mean(2, 3, ?) = 4", "mean(8, 13, ?) = 12", "mean(20, 35, ?) = 40", "mean(45, 50, ?) = 60"], Instances(Catalog, Catalog.Checks["statistics.mean-missing.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_mean_check_resolves_to_the_reviewed_questions()
    {
        // specs/033: no numbers its lesson steps through, each with a middle number other than its mean.
        Assert.Equal(["mean(2, 9, 4)", "mean(3, 18, 12)", "mean(15, 90, 45)", "mean(30, 55, 95)"], Instances(Catalog, Catalog.Checks["statistics.mean.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_angles_check_resolves_to_the_reviewed_questions()
    {
        // specs/032: no figure its lesson steps through, a line, two triangles, and a point.
        Assert.Equal(["angle(35, 0, 0)", "angle(75, 40, 1)", "angle(140, 95, 2)", "angle(40, 105, 1)"], Instances(Catalog, Catalog.Checks["geometry.angles.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_volume_units_check_resolves_to_the_reviewed_questions()
    {
        // specs/030: no volume its lesson steps through, both ways on the ladder, one and three steps apart.
        Assert.Equal(["volume(4, 100, 1)", "volume(30, 10, 100)", "volume(6, 1000, 10)", "volume(5000, 1, 1000)"], Instances(Catalog, Catalog.Checks["geometry.volume-units.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_time_units_check_resolves_to_the_reviewed_questions()
    {
        // specs/029: no time its lesson steps through, both ways on the ladder, with days, and one where 100 misleads.
        Assert.Equal(["time(5, 3600, 60)", "time(240, 1, 60)", "time(4, 86400, 3600)", "time(600, 60, 3600)"], Instances(Catalog, Catalog.Checks["geometry.time-units.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_length_units_check_resolves_to_the_reviewed_questions()
    {
        // specs/028: no length its lesson steps through, both ways on the ladder, and km.
        Assert.Equal(["length(6, 100, 10)", "length(800, 10, 1000)", "length(7, 1000000, 1000)", "length(12, 1000, 1)"], Instances(Catalog, Catalog.Checks["geometry.length-units.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_place_value_check_resolves_to_the_reviewed_questions()
    {
        // specs/027: no number its lesson steps through or takes apart, and one with a zero holding a place.
        Assert.Equal(["place(7, 73, 10)", "place(5, 582, 100)", "place(9, 906, 100)", "place(1, 1462, 1000)"], Instances(Catalog, Catalog.Checks["numbers.place-value.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_rounding_check_resolves_to_the_reviewed_questions()
    {
        // specs/026: no number its lesson rounds, and one question for each slip: halfway, two steps.
        Assert.Equal(["round(68, 10)", "round(452, 10)", "round(749, 100)", "round(650, 100)"], Instances(Catalog, Catalog.Checks["numbers.rounding.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_common_factors_check_resolves_to_the_reviewed_questions()
    {
        // specs/025: no pair its lesson lists or steps through.
        Assert.Equal(["lcm(6, 9)", "gcd(16, 24)", "lcm(4, 10)", "gcd(18, 45)"], Instances(Catalog, Catalog.Checks["numbers.factors-and-multiples.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_equation_check_resolves_to_the_reviewed_questions()
    {
        // specs/023: no equation its lesson solves or steps through.
        Assert.Equal(["x − 6 = −2", "−6x = 42", "3x + 8 = −7", "−2x − 3 = 9"], Instances(Catalog, Catalog.Checks["algebra.linear-equations.check@1"]).Select(i => i.Prompt));
    }

    [Fact]
    public void The_l_shapes_of_the_last_check_are_the_reviewed_ones()
    {
        Assert.Equal([(2, 1), (3, 4), (4, 3), (3, 1)], Instances(Catalog, Catalog.Checks["geometry.area-perimeter.check@1"]).Select(i => (i.C!.Value, i.D!.Value)));
    }

    [Fact]
    public void The_grids_of_the_percent_check_are_the_reviewed_ones()
    {
        Assert.Equal([24, 90], Instances(Catalog, Catalog.Checks["numbers.percent.check@1"]).Take(2).Select(i => i.A));
    }

    [Fact]
    public void Two_seeds_that_give_the_same_question_are_caught()
    {
        // Another seed of within-10 that gives 7 + 3, the pilot's first question (seed 22).
        var definition = Catalog.Definitions["numbers.addition.within-10@1"];
        var generator = GeneratorRegistry.Default();
        Assert.True(generator.TryGet(definition.Generator!.Key, out var pair));
        var twin = Enumerable.Range(0, 10_000).Select(s => (ulong)s)
            .First(s => s != 22 && pair.Generate(definition, new Seed(s)) == (7, 3));

        using var temp = new TempContent();
        temp.CopyRepositoryContent();
        temp.Rewrite("checks/numbers/addition-within-20.json", text =>
        {
            const string second = "\"seed\": \"24\"";
            Assert.Contains(second, text, StringComparison.Ordinal);
            return text.Replace(second, $"\"seed\": \"{twin}\"", StringComparison.Ordinal);
        });
        var catalog = ContentLoader.Load(temp.Root); // the loader accepts it: only resolution can tell

        var repeat = Assert.Single(Catalog.Checks.Keys.SelectMany(k => Repeats(catalog, catalog.Checks[k])));
        Assert.Equal("numbers.addition.check-within-20@1 questions[1] is the same question as questions[0]: 7 + 3", repeat);
    }
}
