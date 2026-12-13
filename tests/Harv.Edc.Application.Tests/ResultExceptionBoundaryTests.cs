using Harv.Edc.Application.Exceptions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Tests;

public sealed class ResultExceptionBoundaryTests
{
    [Fact]
    public async Task ExecuteAsync_ReturnsSuccessValue()
    {
        var result = await ResultExceptionBoundary.ExecuteAsync<string>(
            () => Task.FromResult(Result<string>.Ok("value")));

        Assert.Equal("value", Assert.IsType<Result<string>.Success>(result).Value);
    }

    [Fact]
    public async Task ExecuteAsync_MapsValidationErrors()
    {
        IReadOnlyDictionary<string, string[]> errors = new Dictionary<string, string[]> { ["Name"] = ["Required"] };

        var result = await ResultExceptionBoundary.ExecuteAsync<string>(
            () => Task.FromException<Result<string>>(new RequestValidationException(errors)));

        var error = Assert.IsType<Error.Validation>(Assert.IsType<Result<string>.Failure>(result).Error);
        Assert.Equal(new[] { "Required" }, error.Errors["Name"]);
    }

    [Fact]
    public async Task ExecuteAsync_MapsNotFound()
    {
        var result = await ResultExceptionBoundary.ExecuteAsync<string>(
            () => Task.FromException<Result<string>>(new ResourceNotFoundException()));

        Assert.IsType<Error.NotFound>(Assert.IsType<Result<string>.Failure>(result).Error);
    }

    [Fact]
    public async Task ExecuteAsync_MapsConflictAndDomainErrors()
    {
        var conflict = await ResultExceptionBoundary.ExecuteAsync<string>(
            () => Task.FromException<Result<string>>(new ResourceConflictException("duplicate")));
        var domain = await ResultExceptionBoundary.ExecuteAsync<string>(
            () => Task.FromException<Result<string>>(new DomainException("invalid state")));

        Assert.Equal("duplicate", Assert.IsType<Error.Conflict>(Assert.IsType<Result<string>.Failure>(conflict).Error).Message);
        Assert.Equal("invalid state", Assert.IsType<Error.DomainRuleViolation>(Assert.IsType<Result<string>.Failure>(domain).Error).Message);
    }

    [Fact]
    public async Task ExecuteAsync_PropagatesUnexpectedExceptions()
    {
        var exception = new InvalidOperationException("unexpected");

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ResultExceptionBoundary.ExecuteAsync<string>(() => Task.FromException<Result<string>>(exception)));

        Assert.Same(exception, actual);
    }

    [Fact]
    public async Task ExecuteAsync_PropagatesCancellation()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ResultExceptionBoundary.ExecuteAsync<string>(() => Task.FromCanceled<Result<string>>(source.Token)));

        Assert.Equal(source.Token, exception.CancellationToken);
    }
}
