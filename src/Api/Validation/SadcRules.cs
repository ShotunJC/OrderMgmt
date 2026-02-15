namespace Api.Validation;

public static class SadcRules
{
    // ISO 3166-1 alpha-2 → allowed ISO 4217 currencies
    // Ref list in brief (page 6) :contentReference[oaicite:1]{index=1}
    private static readonly Dictionary<string, HashSet<string>> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AO"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "AOA" },
        ["BW"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "BWP" },
        ["KM"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "KMF" },
        ["CD"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "CDF" },
        ["SZ"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SZL" },
        ["LS"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "LSL" },
        ["MG"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "MGA" },
        ["MW"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "MWK" },
        ["MU"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "MUR" },
        ["MZ"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "MZN" },
        ["NA"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "NAD" },
        ["SC"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SCR" },
        ["ZA"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ZAR" },
        ["TZ"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "TZS" },
        ["ZM"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ZMW" },
        ["ZW"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ZWL", "USD" } // allow both
    };

    public static bool IsSadCountry(string? countryCode)
        => !string.IsNullOrWhiteSpace(countryCode) && Allowed.ContainsKey(countryCode.Trim());

    public static bool IsAllowedCurrency(string? countryCode, string? currencyCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || string.IsNullOrWhiteSpace(currencyCode)) return false;
        return Allowed.TryGetValue(countryCode.Trim(), out var set) && set.Contains(currencyCode.Trim());
    }

    public static IReadOnlyCollection<string> GetAllowedCurrencies(string countryCode)
        => Allowed.TryGetValue(countryCode.Trim(), out var set) ? set.ToArray() : Array.Empty<string>();

    // Bonus note: CMA (ZAR, NAD, LSL, SZL) — mention implications in README later :contentReference[oaicite:2]{index=2}
    public static readonly HashSet<string> CommonMonetaryAreaCurrencies =
        new(StringComparer.OrdinalIgnoreCase) { "ZAR", "NAD", "LSL", "SZL" };
}
