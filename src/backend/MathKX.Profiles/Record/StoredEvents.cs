using System.Text.Json;
using System.Text.Json.Nodes;
using MathKX.Domain.Explanations;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Profiles.Record;

/// <summary>An answer as judged by the service: its event, the validation response in it, and whether it was readable.</summary>
internal sealed record JudgedAnswer(JsonObject Event, JsonObject Response, bool IsSubmission);

/// <summary>
/// The events a delivery stores, for work done signed in and for imported guest work alike. Results, and which steps
/// reveal an answer, are the service's own, from <c>MathKX.Domain</c> (FR-023, FR-029).
/// </summary>
internal static class StoredEvents
{
    private static readonly HashSet<string> SupportKinds = new(StringComparer.Ordinal)
    {
        "visual-help-opened", "counting", "counting-complete", "explanation-open", "lesson-opened", "lesson-reveal", "answer-reveal",
    };

    private static readonly HashSet<string> ChallengeRequests = new(StringComparer.Ordinal) { "easier", "harder", "another", "same" };

    private static readonly HashSet<string> ChallengeOutcomes = new(StringComparer.Ordinal) { "requested", "applied", "cleared", "unavailable" };

    /// <summary>
    /// A submission, or input guidance when the text is no number. <paramref name="hadGuidance"/>: the learner got input
    /// guidance for this text at the time. A number with a minus sign or an en dash, which was no number before specs/015, or
    /// with spaces between its thousands, which was none before specs/086, then stays guidance, so an earlier record does not gain a wrong answer.
    /// </summary>
    public static JudgedAnswer Judge(ValidatorRegistry validators, Instance instance, string submissionId, string originalText, string writeId, bool hadGuidance = false)
    {
        var validator = validators.Get(instance.Validator);
        var artifact = validator.Read(originalText);
        if (hadGuidance && (artifact.IsReadByItsSign || artifact.IsReadByItsSpaces))
        {
            artifact = artifact with { Value = null, Number = null };
        }

        var result = validator.Validate(instance, artifact);
        var response = ResponseOf(result, submissionId);
        var guidance = result.Status == ValidationStatus.InvalidResponse;
        var answer = new JsonObject
        {
            ["type"] = guidance ? "input-guidance" : "submission",
            ["submissionId"] = submissionId,
            ["originalText"] = artifact.OriginalText,
        };
        if (!guidance)
        {
            // A fraction is stored as text, "6/8", which is how the validator's values write it (specs/016), and a decimal as
            // "1.25" (specs/061), and a mixed number as "2 3/4" with a no-break space (specs/071).
            answer["value"] = artifact switch
            {
                { Kind: ResponseArtifact.Fraction, Value: int top } => FractionAnswerValidator.Written(top, artifact.Denominator),
                { Kind: ResponseArtifact.Mixed, Value: int over } => MixedAnswerValidator.Written(artifact.Wholes, over, artifact.Denominator),
                { Kind: ResponseArtifact.Decimal, Number: decimal number } => DecimalText.Written(number),
                _ => artifact.Value,
            };
            answer["status"] = result.Status.ToWire();
        }

        answer["code"] = result.Code;
        answer[DeliveryEvents.WriteId] = writeId;
        answer[DeliveryEvents.Response] = response.DeepClone();
        return new JudgedAnswer(answer, response, !guidance);
    }

    /// <summary>An event other than an answer, or why it is refused. <paramref name="resolve"/> is asked only when a step needs the question.</summary>
    public static (JsonObject? Event, string? Refusal) Read(EventWrite write, Func<Instance?> resolve)
    {
        var happened = new JsonObject { ["type"] = write.Type };
        switch (write.Type)
        {
            case "support" when write.SupportKind is "help-step" or "explanation-step":
                if (resolve() is not { } instance)
                {
                    return (null, RecordRefusals.Unresolvable);
                }

                var kind = write.SupportKind == "help-step" ? StepKind.Help : StepKind.Explanation;
                if (Reveals(instance, kind, write.Step) is not { } reveals)
                {
                    return (null, RecordRefusals.UnknownStep);
                }

                happened["kind"] = write.SupportKind;
                happened["step"] = write.Step;
                happened["reveals"] = reveals; // the service's own (R12)
                break;
            case "support" when write.SupportKind is not null && SupportKinds.Contains(write.SupportKind):
                happened["kind"] = write.SupportKind;
                break;
            case "challenge-request" when write.Request is not null && ChallengeRequests.Contains(write.Request)
                && write.Outcome is not null && ChallengeOutcomes.Contains(write.Outcome):
                happened["request"] = write.Request;
                happened["outcome"] = write.Outcome;
                break;
            case "skipped" or "ended":
                break;
            default:
                return (null, RecordRefusals.Invalid); // an answer among them: those are judged
        }

        happened[DeliveryEvents.WriteId] = write.WriteId;
        return (happened, null);
    }

    /// <summary>The same JSON as <c>POST /api/validations</c> answers.</summary>
    private static JsonObject ResponseOf(ValidationResult result, string submissionId) => new()
    {
        ["status"] = result.Status.ToWire(),
        ["code"] = result.Code,
        ["values"] = JsonSerializer.SerializeToNode(result.Values, JsonSerializerOptions.Web),
        ["validator"] = new JsonObject { ["name"] = result.Validator.Name, ["version"] = result.Validator.Version },
        ["submissionId"] = submissionId,
    };

    /// <summary>Whether a step of the question shows the answer, or <c>null</c> when it has no such step.</summary>
    private static bool? Reveals(Instance instance, StepKind kind, int? step)
    {
        if (StepModels.RepresentationFor(instance, kind) is not { } representation)
        {
            return null;
        }

        var steps = StepModels.For(instance, representation, kind);
        return step is { } index && index >= 0 && index < steps.Count ? steps[index].Reveals : null;
    }
}
