using Harv.Edc.Api.Localization;
using Harv.Edc.Application.Exceptions;
using Harv.Edc.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api;

public sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // The client disconnected mid-request (navigation, refresh, timeout):
        // EF surfaces RequestAborted as a cancellation — there is nobody left
        // to write a response to, so treat it as handled.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
            return true;

        var (statusCode, title, detail, code, errors) = exception switch
        {
            RequestValidationException validation => (
                StatusCodes.Status400BadRequest,
                "Request validation failed",
                validation.Message,
                "validation_failed",
                validation.Errors),
            ResourceNotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "Resource not found",
                notFound.Message,
                "not_found",
                (IReadOnlyDictionary<string, string[]>?)null),
            ResourceConflictException conflict => (
                StatusCodes.Status409Conflict,
                "Conflict",
                conflict.Message,
                "conflict",
                (IReadOnlyDictionary<string, string[]>?)null),
            DomainException domainException => (
                StatusCodes.Status409Conflict,
                "Domain rule violation",
                domainException.Message,
                "domain_rule_violation",
                (IReadOnlyDictionary<string, string[]>?)null),
            _ => (0, string.Empty, string.Empty, string.Empty, (IReadOnlyDictionary<string, string[]>?)null),
        };

        if (statusCode == 0)
            return false;

        httpContext.Response.StatusCode = statusCode;
        var extensions = new Dictionary<string, object?> { ["code"] = code };
        if (errors is not null)
            extensions["errors"] = errors.ToDictionary(
                entry => entry.Key, entry => entry.Value.Select(ApiMessages.Translate).ToArray());

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = ApiMessages.Translate(title),
                Detail = ApiMessages.Translate(detail),
                Extensions = extensions,
            },
            Exception = exception,
        });
    }
}
