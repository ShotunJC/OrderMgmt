using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Api.Tests;

public sealed class OrdersApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public OrdersApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task CreateOrder_Returns201_AndLocation()
    {
        var customerId = await CreateCustomerAsync();

        var request = new
        {
            customerId,
            currencyCode = "ZAR",
            lineItems = new[]
            {
                new { productSku = "SKU1", quantity = 2, unitPrice = 10.00m }
            }
        };

        var msg = new HttpRequestMessage(HttpMethod.Post, "/api/orders")
        {
            Content = JsonContent.Create(request)
        };

        var res = await _client.SendAsync(msg);

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        res.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task GetOrderById_Returns200_AndEtagHeader()
    {
        var (orderId, _) = await CreateOrderAsync();

        var res = await _client.GetAsync($"/api/orders/{orderId}");
        res.StatusCode.Should().Be(HttpStatusCode.OK);

        res.Headers.TryGetValues("ETag", out var etags).Should().BeTrue();
        etags!.First().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task UpdateStatus_WithoutIfMatch_Returns428()
    {
        var (orderId, _) = await CreateOrderAsync();

        var req = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{orderId}/status")
        {
            Content = JsonContent.Create(new { newStatus = 1 })
        };

        req.AddIdempotency(Guid.NewGuid().ToString());
        // no If-Match

        var res = await _client.SendAsync(req);

        res.StatusCode.Should().Be(HttpStatusCode.PreconditionRequired);
    }


    [Fact]
    public async Task UpdateStatus_WithWrongEtag_Returns412()
    {
        var (orderId, _) = await CreateOrderAsync();

        var req = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{orderId}/status")
        {
            Content = JsonContent.Create(new { newStatus = 1 })
        };

        req.AddIdempotency(Guid.NewGuid().ToString());

        // Valid ETag syntax, but intentionally wrong value
        req.AddIfMatch("\"AAAAAA==\"");

        var res = await _client.SendAsync(req);

        res.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
    }


    [Fact]
    public async Task UpdateStatus_SameIdempotencyKey_ReturnsSameResult()
    {
        var (orderId, etag) = await CreateOrderAsync();

        var idemKey = Guid.NewGuid().ToString();
        var update = new { newStatus = 1 }; // e.g. Paid

        async Task<HttpResponseMessage> Send()
        {
            var req = new HttpRequestMessage(HttpMethod.Put, $"/api/orders/{orderId}/status")
            {
                Content = JsonContent.Create(update)
            };
            req.AddIdempotency(idemKey);
            req.AddIfMatch(etag);
            return await _client.SendAsync(req);
        }

        var first = await Send();
        var second = await Send();

        second.StatusCode.Should().Be(first.StatusCode);

        var b1 = await first.Content.ReadAsStringAsync();
        var b2 = await second.Content.ReadAsStringAsync();
        b2.Should().Be(b1);
    }

    // -------------------------
    // Helpers
    // -------------------------

    private async Task<Guid> CreateCustomerAsync()
    {
        var request = new
        {
            name = "Test Customer",
            email = $"{Guid.NewGuid():N}@example.com",
            countryCode = "ZA"
        };

        var res = await _client.PostAsJsonAsync("/api/customers", request);
        res.StatusCode.Should().Be(HttpStatusCode.Created);

        var json = await res.Content.ReadAsStringAsync();
        return ReadGuid(json, "id");
    }

    private async Task<(Guid orderId, string etag)> CreateOrderAsync()
    {
        var customerId = await CreateCustomerAsync();

        var request = new
        {
            customerId,
            currencyCode = "ZAR",
            lineItems = new[]
            {
                new { productSku = "SKU1", quantity = 1, unitPrice = 5.00m }
            }
        };

        var res = await _client.PostAsJsonAsync("/api/orders", request);
        res.StatusCode.Should().Be(HttpStatusCode.Created);

        // Your Create endpoint sets ETag from resp.ETag
        res.Headers.TryGetValues("ETag", out var etags).Should().BeTrue();
        var etag = etags!.First();

        var json = await res.Content.ReadAsStringAsync();
        var orderId = ReadGuid(json, "id");

        return (orderId, etag);
    }

    private static Guid ReadGuid(string json, string propertyName)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty(propertyName, out var prop))
            throw new InvalidOperationException($"Response JSON did not contain '{propertyName}'. JSON: {json}");

        if (prop.ValueKind == JsonValueKind.String && Guid.TryParse(prop.GetString(), out var g))
            return g;

        // Sometimes GUIDs come through as raw
        if (prop.ValueKind == JsonValueKind.Undefined || prop.ValueKind == JsonValueKind.Null)
            throw new InvalidOperationException($"'{propertyName}' was null/undefined. JSON: {json}");

        return Guid.Parse(prop.ToString());
    }
}
