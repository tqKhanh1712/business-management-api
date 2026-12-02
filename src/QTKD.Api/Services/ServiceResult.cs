namespace QTKD.Api.Services;

using QTKD.Api.Dtos;

/// <summary>
/// Kết quả chuẩn hóa cho tầng Service giúp tách biệt logic nghiệp vụ khỏi HTTP.
/// </summary>
public class ServiceResult<T>
{
    public bool IsSuccess { get; private init; }
    public int StatusCode { get; private init; }
    public T? Data { get; private init; }
    public ApiErrorResponse? Error { get; private init; }

    public static ServiceResult<T> Ok(T data) => new()
    {
        IsSuccess = true,
        StatusCode = 200,
        Data = data
    };

    public static ServiceResult<T> Created(T data) => new()
    {
        IsSuccess = true,
        StatusCode = 201,
        Data = data
    };

    public static ServiceResult<T> Fail(int statusCode, string errorCode, string message, List<string>? details = null) => new()
    {
        IsSuccess = false,
        StatusCode = statusCode,
        Error = new ApiErrorResponse(errorCode, message, details)
    };
}
