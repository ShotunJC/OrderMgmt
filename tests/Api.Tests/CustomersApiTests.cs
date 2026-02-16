using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace Api.Tests;

public sealed class CustomersApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CustomersApiTests(CustomWebApplicationFactory factory)
        => _client = factory.CreateClient();

    [Fact]
    public async Task CreateCustomer_Returns201()
    {
        var request = new
        {
            name = "Test Customer",
            email = "test@example.com",
            countryCode = "ZA"
        };

        var res = await _client.PostAsJsonAsync("/api/customers", request);
        res.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task ListCustomers_Returns200()
    {
        var res = await _client.GetAsync("/api/customers?page=1&pageSize=20&search=");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
