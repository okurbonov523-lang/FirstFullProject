using System.Security.Claims;
using Application.Common;
using Application.Results;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

public class BaseController : ControllerBase
{
    protected int CurrentUserId =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    protected string CurrentUserRole =>
        User.FindFirst(ClaimTypes.Role)!.Value;

    protected IActionResult HandleError<T>(Result<T> result)
    {
        // The body must stay the full Result<T> envelope ({isSuccess, data, error, errorType}) on
        // every branch, not just result.Error - BlazorApp's ApiClientBase deserializes every
        // response (success or failure) expecting that same shape. Passing a bare string here
        // silently breaks error-message deserialization client-side: it falls back to a generic
        // "Request failed with status {code}" instead of showing the real message.
        return result.ErrorType switch
        {
            ErrorType.BadRequest => BadRequest(result),
            ErrorType.Validation => BadRequest(result),
            ErrorType.NotFound => NotFound(result),
            ErrorType.Conflict => Conflict(result),
            ErrorType.Unauthorized => Unauthorized(result),
            ErrorType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, result),
            ErrorType.NoChange => Ok(result),
            _ => StatusCode(StatusCodes.Status500InternalServerError, result)
        };
    }
}