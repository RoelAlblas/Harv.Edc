namespace Harv.Edc.BuildingBlocks.Results;

public abstract record Result
{
    private Result() { }

    public sealed record Success : Result;

    public sealed record Failure(Error Error) : Result;

    public static Result Ok() => new Success();
    public static Result Fail(Error error) => new Failure(error);
    public static Result NotFound() =>
        Fail(new Error.NotFound());
    public static implicit operator Result(Error error) => new Failure(error);
    public static implicit operator Result(Error.NotFound error) => new Failure(error);

    public static Result<T> Ok<T>(T value) => new Result<T>.Success(value);
    public static Result<T> Fail<T>(Error error) => new Result<T>.Failure(error);
}

public abstract record Result<T>
{
    private Result() { }

    public sealed record Success(T Value) : Result<T>;

    public sealed record Failure(Error Error) : Result<T>;

    public static Result<T> Ok(T value) => new Success(value);
    public static Result<T> Fail(Error error) => new Failure(error);
    public static implicit operator Result<T>(Error error) => new Failure(error);

    public static Result<T> NotFound() =>
        new Failure(new Error.NotFound());
}
