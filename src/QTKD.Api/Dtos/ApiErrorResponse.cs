namespace QTKD.Api.Dtos;

public record ApiErrorResponse(
    string ErrorCode,
    string Message,
    List<string>? Details = null
);
