using MathKX.Api.Dto;
using MathKX.Domain.Instances;
using MathKX.Domain.Results;
using MathKX.Domain.Validators;

namespace MathKX.Api.Endpoints;

public static class ValidationsEndpoints
{
    public static IEndpointRouteBuilder MapValidations(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/validations", Validate);
        return app;
    }

    public static IResult Validate(ValidationRequestDto? request, InstanceResolver resolver, ValidatorRegistry validators)
    {
        if (request?.Identity is null || string.IsNullOrWhiteSpace(request.Identity.DefinitionId) || request.Artifact is null || string.IsNullOrWhiteSpace(request.Artifact.Kind) || request.Artifact.OriginalText is null)
        {
            return Problems.BadRequest("invalid-artifact", "The request needs identity { definitionId, version, seed } and artifact { kind, originalText }.");
        }

        if (request.Artifact.Kind is not (ResponseArtifact.Integer or ResponseArtifact.Fraction or ResponseArtifact.Decimal or ResponseArtifact.Mixed))
        {
            return Problems.BadRequest("invalid-artifact", $"Artifact kind '{request.Artifact.Kind}' is not supported; the pilot accepts 'integer', 'fraction', 'decimal', and 'mixed'.");
        }

        if (!InstancesEndpoints.TryParseSeed(request.Identity.Seed, out var seed, out var problem))
        {
            return problem!;
        }

        try
        {
            // The instance is always re-resolved from the identity; operands from the client are never trusted.
            var instance = resolver.Resolve(new InstanceIdentity(request.Identity.DefinitionId, request.Identity.Version, seed));
            var validator = validators.Get(instance.Validator);
            if (request.Artifact.Kind != validator.AnswerKind)
            {
                return Problems.BadRequest("invalid-artifact", $"The question asks for an answer of kind '{validator.AnswerKind}', not '{request.Artifact.Kind}'.");
            }

            var result = validator.Validate(instance, validator.Read(request.Artifact.OriginalText));
            return Results.Ok(ValidationResponseDto.From(result, request.SubmissionId));
        }
        catch (UnknownDefinitionException error)
        {
            return Problems.NotFound("unknown-definition", error.Message);
        }
        catch (MissingSeedException error)
        {
            return Problems.BadRequest("invalid-seed", error.Message);
        }
    }
}
