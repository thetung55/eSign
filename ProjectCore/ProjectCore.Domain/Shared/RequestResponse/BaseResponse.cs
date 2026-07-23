using System.Reflection;

namespace ProjectCore.Domain.Shared.RequestResponse;

public class BaseResponse
{
    /// <summary>
    /// Unique trace identifier
    /// </summary>
    public string? TraceId { get; set; }
    public string? SpanId { get; set; }

    /// <summary>
    /// Include traceparent in the next request's header for end-to-end tracing
    /// </summary>
    public string? TraceParent { get; set; }

    /// <summary>
    /// Timestamp of request. Timezone UTC
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Error code. Structure: {NAME}:{YY}00000
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// List of error codes by field in case HttpStatusCode = 400
    /// </summary>
    public BaseResponseError? Error { get; set; }

    public BaseResponse() { }

    public BaseResponse(string code, BaseResponseError? error = null)
    {
        TraceId = System.Diagnostics.Activity.Current?.TraceId.ToString();
        SpanId = System.Diagnostics.Activity.Current?.SpanId.ToString();
        TraceParent = TraceId is null || SpanId is null ? null : $"00-{TraceId}-{SpanId}-01";
        Timestamp = DateTime.UtcNow;
        Code = GenerateCode(code);
        Error = error;
    }

    public static string GenerateCode(string code)
    {
        var assemblyName = Assembly.GetEntryAssembly()!.GetName().Name!;
        if (code.StartsWith(assemblyName))
            return code;

        return $"{assemblyName}:{code}";
    }
}

public class BaseResponse<T> : BaseResponse
{
    /// <summary>
    /// Response data
    /// </summary>
    public T? Data { get; set; }

    public BaseResponse() { }

    public BaseResponse(string code, BaseResponseError? error = null)
        : base(code, error)
    {
    }

    public BaseResponse(string code, T data, BaseResponseError? error = null)
        : base(code, error)
    {
        Data = data;
    }
}
