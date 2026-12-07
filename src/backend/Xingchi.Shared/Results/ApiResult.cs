namespace Xingchi.Shared.Results;

/// <summary>统一 API 响应包装。</summary>
public class ApiResult<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }
    public string? Code { get; set; }

    public static ApiResult<T> Ok(T data) => new() { Success = true, Data = data };
    public static ApiResult<T> Fail(string message, string? code = null) =>
        new() { Success = false, Message = message, Code = code };
}

/// <summary>非泛型响应。</summary>
public class ApiResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? Code { get; set; }

    public static ApiResult Ok() => new() { Success = true };
    public static ApiResult Fail(string message, string? code = null) =>
        new() { Success = false, Message = message, Code = code };
}
