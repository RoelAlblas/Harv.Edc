using Harv.Edc.Api.Localization;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Harv.Edc.Api.Features.Shared;

public static class ErrorHttpMapper
{
    public static ProblemHttpResult ToHttpResult(this Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error is Error.Validation validation)
            extensions["errors"] = validation.Errors.ToDictionary(
                entry => entry.Key, entry => entry.Value.Select(ApiMessages.Translate).ToArray());

        return TypedResults.Problem(
            statusCode: error switch
            {
                Error.Validation => StatusCodes.Status400BadRequest,
                Error.InvalidCredentials => StatusCodes.Status401Unauthorized,
                Error.NotFound => StatusCodes.Status404NotFound,
                Error.NotSupportedOperation => StatusCodes.Status422UnprocessableEntity,
                Error.Conflict or Error.DomainRuleViolation => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError,
            },
            detail: error is Error.NotSupportedOperation unsupported && ApiMessages.IsDutch
                ? $"{unsupported.EntityName} ondersteunt '{unsupported.Operation}' niet."
                : ApiMessages.Translate(error.Message),
            extensions: extensions);
    }
}
