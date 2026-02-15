namespace Api.Contracts
{
    public sealed record CreateCustomerRequest(string Name, string Email, string CountryCode);

    public sealed record CustomerResponse(
        Guid Id,
        string Name,
        string Email,
        string CountryCode,
        DateTime CreatedAtUtc
    );

    public sealed record PagedResponse<T>(
        IReadOnlyList<T> Items,
        int Page,
        int PageSize,
        int TotalCount
    );
}
