using Application.Common;

namespace Application.Results;

public class Result<T>
{
    public bool IsSuccess { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public ErrorType? ErrorType { get; set; }

    // Parameterless constructor exists so System.Text.Json (used by BlazorApp's HTTP clients to
    // deserialize WebApi responses) can materialize this type via its public property setters.
    // Application/WebApi code should keep using the Ok/Fail factories below, not this directly.
    public Result() { }

    private Result(T? data)
    {
        IsSuccess = true;
        Data = data;
    }

    private Result(string error, ErrorType errorType)
    {
        IsSuccess = false;
        Data = default;
        Error = error;
        ErrorType = errorType;
    }

    public static Result<T> Ok(T? data) => new(data);

    public static Result<T> Fail(string error, ErrorType errorType = Common.ErrorType.Unknown) => new(error, errorType);
}