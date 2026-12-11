namespace Unfollowers.SharedKernel;

public enum ErrorType { Validation, NotFound, Conflict, Unauthorized, Forbidden, Failure }

/// <summary>A stable, machine-readable business failure. Never carries secrets or stack traces.</summary>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
}

public class Result
{
    protected Result(bool ok, Error? error) { IsSuccess = ok; Error = error; }
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }
    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, null);
    public static Result<T> Failure<T>(Error error) => new(default, false, error);
    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<T> : Result
{
    internal Result(T? value, bool ok, Error? error) : base(ok, error) { _value = value; }
    private readonly T? _value;
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("Result is a failure.");
    public static implicit operator Result<T>(Error error) => Failure<T>(error);
    public static implicit operator Result<T>(T value) => Success(value);
}
