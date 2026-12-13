using System.Diagnostics;
using Harv.Edc.BuildingBlocks.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Harv.Edc.Api.Features.Shared;

public static class ResultExtensions
{
    public static Results<Created<TValue>, ProblemHttpResult> ToCreatedAt<TValue>(
        this Result<TValue> result,
        Func<TValue, string?> location) =>
        result switch
        {
            Result<TValue>.Success { Value: var value } => TypedResults.Created(location(value), value),
            Result<TValue>.Failure { Error: var error } => error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };

    public static Ok<TResponse> ToOk<TValue, TResponse>(
        this TValue value,
        Func<TValue, TResponse> map) =>
        TypedResults.Ok(map(value));

    public static Results<Ok<TResponse>, ProblemHttpResult> ToOk<TValue, TResponse>(
        this Result<TValue> result,
        Func<TValue, TResponse> map) =>
        result switch
        {
            Result<TValue>.Success { Value: var value } => TypedResults.Ok(map(value)),
            Result<TValue>.Failure { Error: var error } => error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };

    public static Results<Ok<TValue>, ProblemHttpResult> ToOk<TValue>(this Result<TValue> result) =>
        result switch
        {
            Result<TValue>.Success { Value: var value } => TypedResults.Ok(value),
            Result<TValue>.Failure { Error: var error } => error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };

    public static Ok<TValue> ToOk<TValue>(this TValue value) =>
        TypedResults.Ok(value);

    public static Results<Created<TResponse>, ProblemHttpResult> ToCreated<TValue, TResponse>(
        this Result<TValue> result,
        Func<TValue, TResponse> map) =>
        result switch
        {
            Result<TValue>.Success { Value: var value } => TypedResults.Created((string?)null, map(value)),
            Result<TValue>.Failure { Error: var error } => error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };

    public static Results<Created<TValue>, ProblemHttpResult> ToCreated<TValue>(this Result<TValue> result) =>
        result switch
        {
            Result<TValue>.Success { Value: var value } => TypedResults.Created((string?)null, value),
            Result<TValue>.Failure { Error: var error } => error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };

    public static Results<NoContent, ProblemHttpResult> ToNoContent(this Result result) =>
        result switch
        {
            Result.Success => TypedResults.NoContent(),
            Result.Failure { Error: var error } => error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };

    public static Results<NoContent, ProblemHttpResult> ToNoContent<TValue>(this Result<TValue> result) =>
        result switch
        {
            Result<TValue>.Success => TypedResults.NoContent(),
            Result<TValue>.Failure { Error: var error } => error.ToHttpResult(),
            _ => throw new UnreachableException(),
        };
}
