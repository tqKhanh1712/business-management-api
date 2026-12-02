namespace QTKD.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Services;

public abstract class QtkdControllerBase : ControllerBase
{
    protected ActionResult<T> FromServiceResult<T>(ServiceResult<T> result, string? createdLocation = null)
    {
        if (result.IsSuccess)
        {
            return result.StatusCode == StatusCodes.Status201Created
                ? Created(createdLocation ?? string.Empty, result.Data)
                : Ok(result.Data);
        }

        return StatusCode(result.StatusCode, result.Error);
    }
}
