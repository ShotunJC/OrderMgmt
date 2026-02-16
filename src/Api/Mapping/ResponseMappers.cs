using Api.Contracts;
using Api.Domain;

namespace Api.Mapping;

public static class ResponseMappers
{
    public static CustomerResponse ToResponse(this Customer c)
        => new(
            c.Id,
            c.Name,
            c.Email,
            c.CountryCode,
            c.CreatedAtUtc
        );

    public static OrderLineItemResponse ToResponse(this OrderLineItem li)
        => new(
            li.Id,
            li.ProductSku,
            li.Quantity,
            li.UnitPrice,
            li.Quantity * li.UnitPrice
        );

    public static OrderResponse ToResponse(this Order o, string? etag = null)
    {
        var lines = o.LineItems.Select(x => x.ToResponse()).ToList();
        var total = lines.Sum(x => x.LineTotal);

        return new OrderResponse(
            o.Id,
            o.CustomerId,
            o.Status,
            o.CreatedAtUtc,
            o.CurrencyCode,
            total,               
            lines,
            etag ?? ""
        );
    }


public static string ToEtag(byte[]? rowVersion)
{
    if (rowVersion is null || rowVersion.Length == 0)
        return "\"\""; // or return null and skip header, but empty ETag is simplest

    return $"\"{Convert.ToBase64String(rowVersion)}\"";
}

}
