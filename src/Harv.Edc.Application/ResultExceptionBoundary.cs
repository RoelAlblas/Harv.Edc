using Harv.Edc.Application.Exceptions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application;

public static class ResultExceptionBoundary
{
    public static async Task<Result<TValue>> ExecuteAsync<TValue>(Func<Task<Result<TValue>>> action)
    {
        try
        {
            return await action();
        }
        catch (RequestValidationException exception)
        {
            return new Error.Validation(exception.Errors);
        }
        catch (ResourceNotFoundException)
        {
            return new Error.NotFound();
        }
        catch (ResourceConflictException exception)
        {
            return new Error.Conflict(exception.Message);
        }
        catch (DomainException exception)
        {
            return new Error.DomainRuleViolation(exception.Message);
        }
    }
}
