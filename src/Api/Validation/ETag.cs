namespace Api.Validation;

public static class ETag
{
    public static string FromRowVersion(byte[] rowVersion)
        => Convert.ToBase64String(rowVersion ?? Array.Empty<byte>());

    public static bool TryParseIfMatch(string? ifMatch, out byte[] rowVersion)
    {
        rowVersion = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(ifMatch)) return false;

        // Allow W/"..." and "..."
        var s = ifMatch.Trim();
        if (s.StartsWith("W/")) s = s[2..].Trim();
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"') s = s[1..^1];

        try
        {
            rowVersion = Convert.FromBase64String(s);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string Quote(string etag) => $"\"{etag}\"";
}
