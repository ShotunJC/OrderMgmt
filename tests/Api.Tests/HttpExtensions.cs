using System.Net.Http.Headers;

namespace Api.Tests;

public static class HttpExtensions
{
    public static void AddIdempotency(this HttpRequestMessage req, string key)
        => req.Headers.TryAddWithoutValidation("Idempotency-Key", key);

    public static void AddIfMatch(this HttpRequestMessage req, string etag)
        => req.Headers.TryAddWithoutValidation("If-Match", etag);
}
