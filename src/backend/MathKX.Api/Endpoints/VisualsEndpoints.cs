using System.Globalization;
using MathKX.Api.Dto;
using MathKX.Domain.Content;
using MathKX.Domain.Explanations;
using MathKX.Domain.Validators;

namespace MathKX.Api.Endpoints;

/// <summary>
/// Models for the visuals a lesson places with authored values (specs/003 contracts/api.md): the step-through
/// make-ten and groups from the same step models as practice, the ten-frame explorer's pairs, and the balance
/// explorer's states (specs/008), the sharing explorer's states (specs/010), the two-step explorer's states
/// (specs/011), the both-sides explorer's states (specs/012), and the number line's places (specs/015). Lesson content,
/// not tied to an instance; the learner app requests them only once the lesson is shown.
/// </summary>
public static class VisualsEndpoints
{
    public const string Explorer = "ten-frame-explorer";
    public const string Balance = "balance-explorer";
    public const string Sharing = "balance-sharing-explorer";
    public const string TwoStep = "balance-two-step-explorer";
    public const string BothSides = "balance-both-sides-explorer";
    public const string NumberLine = "number-line-explorer";

    public static IEndpointRouteBuilder MapVisuals(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/visuals/{type}", Visual);
        return app;
    }

    public static IResult Visual(string type, string? a, string? b, string? c, string? d, string? start, ContentCatalog catalog)
    {
        if (!catalog.VisualComponents.TryGetValue(type, out var component))
        {
            return Problems.NotFound("unknown-visual", $"{type} is not a registered visual component.");
        }

        if (type == Explorer)
        {
            return Results.Ok(new TenFrameExplorerDto(type, TenFrameExplorer.States().Select(s => new TenFrameExplorerStateDto(s.Filled, s.Partner)).ToList()));
        }

        if (type == Balance)
        {
            if (!int.TryParse(a, out var added) || !int.TryParse(b, out var total) || !InAttribute(component, "a", added) || !InAttribute(component, "b", total) || !BalanceExplorer.Supports(added, total))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show x + {a ?? "?"} = {b ?? "?"}: outside its attributes or without a whole-number solution of at least 1.");
            }

            var states = BalanceExplorer.States(added, total).Select(s => new BalanceStateDto(s.Left, s.Right, Tilt(s.Tilt), s.Solved)).ToList();
            return Results.Ok(new BalanceExplorerDto(type, added, total, states));
        }

        if (type == Sharing)
        {
            if (!int.TryParse(a, out var factor) || !int.TryParse(b, out var product) || !InAttribute(component, "a", factor) || !InAttribute(component, "b", product) || !SharingExplorer.Supports(factor, product))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"}x = {b ?? "?"}: outside its attributes or without a whole-number solution from 1 to 5.");
            }

            var shared = SharingExplorer.States(factor, product).Select(s => new SharingStateDto(s.Each, s.Loose, s.Kept, s.Solved)).ToList();
            return Results.Ok(new SharingExplorerDto(type, factor, product, shared));
        }

        if (type == TwoStep)
        {
            if (!int.TryParse(a, out var factor) || !int.TryParse(c, out var addend) || !int.TryParse(b, out var total)
                || !InAttribute(component, "a", factor) || !InAttribute(component, "c", addend) || !InAttribute(component, "b", total) || !TwoStepExplorer.Supports(factor, addend, total))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"}x + {c ?? "?"} = {b ?? "?"}: outside its attributes or without a whole-number solution from 1 to 5.");
            }

            var states = TwoStepExplorer.States(factor, addend, total).Select(s => new TwoStepStateDto(s.Left, s.Right, s.Each, s.Loose, s.Kept, s.Solved)).ToList();
            return Results.Ok(new TwoStepExplorerDto(type, factor, addend, total, states));
        }

        if (type == BothSides)
        {
            if (!int.TryParse(a, out var left) || !int.TryParse(c, out var addend) || !int.TryParse(d, out var right) || !int.TryParse(b, out var total)
                || !InAttribute(component, "a", left) || !InAttribute(component, "c", addend) || !InAttribute(component, "d", right) || !InAttribute(component, "b", total)
                || !BothSidesExplorer.Supports(left, addend, right, total))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"}x + {c ?? "?"} = {d ?? "?"}x + {b ?? "?"}: outside its attributes, without 2 or 3 boxes left once the boxes on the right are off, or without a whole-number solution from 1 to 5.");
            }

            var states = BothSidesExplorer.States(left, addend, right, total).Select(s => new BothSidesStateDto(s.LeftBoxes, s.RightBoxes, s.Left, s.Right, s.Each, s.Loose, s.Kept, s.Solved)).ToList();
            return Results.Ok(new BothSidesExplorerDto(type, left, addend, right, total, left - right, BothSidesExplorer.Sides(left, addend, right, total), states));
        }

        if (type == NumberLine)
        {
            if (!int.TryParse(start, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var from) || !InAttribute(component, "start", from) || !NumberLineExplorer.Supports(from))
            {
                return Problems.BadRequest("unsupported-values", $"{type} cannot start at {start ?? "?"}: outside its attributes.");
            }

            var places = NumberLineExplorer.States(from).Select(s => new NumberLineStateDto(s.Position, s.Steps, s.Steps == 0 ? "none" : s.Left ? "left" : "right")).ToList();
            return Results.Ok(new NumberLineExplorerDto(type, from, places));
        }

        if (component.Representation is null || !catalog.Representations.TryGetValue(component.Representation, out var representation))
        {
            return Problems.NotFound("unknown-visual", $"{type} has no step model.");
        }

        if (!int.TryParse(a, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var va) || !int.TryParse(b, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var vb) || !Supported(component, representation, va, vb))
        {
            return Problems.BadRequest("unsupported-values", $"{type} cannot show {a ?? "?"} and {b ?? "?"}: outside its attributes or the {representation.Name} representation's supports.");
        }

        try
        {
            var steps = StepModels.ForValues(va, vb, representation.Name, StepKind.Explanation, form: component.Form);
            return Results.Ok(new VisualStepsDto(type, va, vb, steps.Select(StepDto.From).ToList()));
        }
        catch (UnsupportedStepsException error)
        {
            return Problems.NotFound("unknown-visual", error.Message);
        }
    }

    private static string Tilt(BalanceTilt tilt) => tilt switch
    {
        BalanceTilt.LeftDown => "left-down",
        BalanceTilt.RightDown => "right-down",
        _ => "balanced",
    };

    private static bool InAttribute(VisualComponentEntry component, string name, int value) =>
        component.Attributes.TryGetValue(name, out var spec) && (spec.Min is null || value >= spec.Min) && (spec.Max is null || value <= spec.Max);

    /// <summary>The same check spec 001's validator makes for a <c>:::visual</c> with these values.</summary>
    private static bool Supported(VisualComponentEntry component, RepresentationEntry representation, int a, int b)
    {
        bool InSupport(string quantity, int value) =>
            !representation.Supports.TryGetValue(quantity, out var bounds) || (value >= bounds.Min && value <= bounds.Max);

        if (!InAttribute(component, "a", a) || !InAttribute(component, "b", b))
        {
            return false;
        }

        if (component.Form is QuestionForms.IntegerSum or QuestionForms.IntegerDifference)
        {
            return b != 0 && InSupport("start", a) && InSupport("change", b) && InSupport("end", component.Form == QuestionForms.IntegerSum ? a + b : a - b);
        }

        return InSupport("operand", a) && InSupport("operand", b) && InSupport("sum", a + b);
    }
}
