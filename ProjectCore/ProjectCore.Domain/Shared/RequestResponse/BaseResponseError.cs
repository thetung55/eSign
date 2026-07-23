namespace ProjectCore.Domain.Shared.RequestResponse;

public class BaseResponseError
{
    public Dictionary<string, List<string>> Fields { get; set; } = new();
}
