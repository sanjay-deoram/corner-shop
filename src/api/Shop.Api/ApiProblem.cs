namespace Shop.Api;

/// <summary>
/// Every expected failure is an RFC 9457 problem response with a stable <c>code</c>.
/// Clients and tests switch on the code; the human-readable text is free to change.
/// </summary>
public static class ApiProblem
{
    public static IResult Create(int status, string code, string title, params (string Key, object? Value)[] extra)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = code };
        foreach (var (key, value) in extra)
        {
            extensions[key] = value;
        }

        return Results.Problem(statusCode: status, title: title, extensions: extensions);
    }
}
