using Api.Contracts;
using Api.Data;
using Api.Domain;
using Api.Mapping;
using Api.Messaging;
using Api.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Api.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IEventPublisher _publisher;

    public OrdersController(AppDbContext db, IEventPublisher publisher)
    {
        _db = db;
        _publisher = publisher;
    }

    [Authorize(Policy = "Orders.Write")]
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create([FromBody] CreateOrderRequest req, CancellationToken ct)
    {
        if (req.CustomerId == Guid.Empty) return BadRequest(new { error = "CustomerId is required" });
        if (string.IsNullOrWhiteSpace(req.CurrencyCode)) return BadRequest(new { error = "CurrencyCode is required" });
        if (req.LineItems is null || req.LineItems.Count == 0) return BadRequest(new { error = "LineItems is required" });

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == req.CustomerId, ct);
        if (customer is null) return NotFound(new { error = "Customer not found" });

        if (!SadcRules.IsSadCountry(customer.CountryCode))
            return BadRequest(new { error = "Customer country is not a valid SADC code" });

        if (!SadcRules.IsAllowedCurrency(customer.CountryCode, req.CurrencyCode))
            return BadRequest(new
            {
                error = "Currency not allowed for customer's country",
                country = customer.CountryCode,
                allowed = SadcRules.GetAllowedCurrencies(customer.CountryCode)
            });

        var order = new Order
        {
            CustomerId = customer.Id,
            CurrencyCode = req.CurrencyCode.Trim().ToUpperInvariant(),
            Status = OrderStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow
        };

        foreach (var li in req.LineItems)
        {
            if (string.IsNullOrWhiteSpace(li.ProductSku)) return BadRequest(new { error = "ProductSku is required" });
            if (li.Quantity <= 0) return BadRequest(new { error = "Quantity must be > 0" });
            if (li.UnitPrice < 0) return BadRequest(new { error = "UnitPrice must be >= 0" });

            order.LineItems.Add(new OrderLineItem
            {
                ProductSku = li.ProductSku.Trim(),
                Quantity = li.Quantity,
                UnitPrice = li.UnitPrice
            });
        }

        order.RecalculateTotal(); // server-side compute total
        order.BumpRowVersion();
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        // Publish OrderCreated (minimal payload; worker can refetch if needed)
        await _publisher.PublishAsync(
            exchange: "order.events",
            routingKey: "order.created",
            message: new { orderId = order.Id, customerId = order.CustomerId, createdAtUtc = order.CreatedAtUtc },
            ct: ct
        );

        // Need rowversion loaded for ETag; re-read (small cost, safe)
        var created = await _db.Orders.AsNoTracking()
            .Include(o => o.LineItems)
            .FirstAsync(o => o.Id == order.Id, ct);

        var resp = ToResponse(created);
        Response.Headers.ETag = ETag.Quote(resp.ETag);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, resp);
    }
    
    [Authorize(Policy = "Orders.Read")]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken ct)
    {
        var order = await _db.Orders
       .AsNoTracking()
       .Include(o => o.LineItems)
       .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order is null) return NotFound();

        var etag = ResponseMappers.ToEtag(order.RowVersion);
        Response.Headers.ETag = $"\"{etag}\""; 

        return Ok(order.ToResponse(etag));
    }
    
    [Authorize(Policy = "Orders.Read")]
    [HttpGet]
    public async Task<ActionResult<PagedResponse<OrderResponse>>> List(
        [FromQuery] Guid? customerId,
        [FromQuery] OrderStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 1;
        if (pageSize > 100) pageSize = 100;

        var q = _db.Orders.AsNoTracking().AsQueryable();

        if (customerId.HasValue && customerId.Value != Guid.Empty)
            q = q.Where(o => o.CustomerId == customerId.Value);

        if (status.HasValue)
            q = q.Where(o => o.Status == status.Value);

        var total = await q.CountAsync(ct);

        // Important: avoid N+1 by projecting line items in one query
        var items = await q
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id,
                o.CustomerId,
                o.Status,
                o.CreatedAtUtc,
                o.CurrencyCode,
                o.TotalAmount,
                o.RowVersion,
                LineItems = o.LineItems.Select(li => new OrderLineItemResponse(
                    li.Id, li.ProductSku, li.Quantity, li.UnitPrice, li.Quantity * li.UnitPrice
                )).ToList()
            })
            .ToListAsync(ct);

        var mapped = items.Select(o =>
        {
            var etag = ETag.FromRowVersion(o.RowVersion);
            return new OrderResponse(
                o.Id, o.CustomerId, o.Status, o.CreatedAtUtc,
                o.CurrencyCode, o.TotalAmount,
                o.LineItems, etag
            );
        }).ToList();

        return Ok(new PagedResponse<OrderResponse>(mapped, page, pageSize, total));
    }

    // PUT /api/orders/{id}/status with Idempotency-Key + If-Match (ETag)
    [Authorize(Policy = "Orders.Admin")]
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<OrderResponse>> UpdateStatus(
        Guid id,
        [FromBody] UpdateOrderStatusRequest req,
        [FromHeader(Name = "Idempotency-Key")] string? idemKey,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken ct)
    {
         if (string.IsNullOrWhiteSpace(idemKey))
            return BadRequest(new { error = "Idempotency-Key header is required" });

        var route = $"/api/orders/{id}/status";

        // If we already processed this idempotency key for this route, return stored response
        var existing = await _db.IdempotencyRecords.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == idemKey && r.Route == route, ct);

        if (existing is not null)
        {
            Response.StatusCode = existing.StatusCode;

            if (existing.StatusCode is >= 200 and < 300)
            {
                var cached = JsonSerializer.Deserialize<OrderResponse>(existing.ResponseBody);
                if (cached is not null)
                {
                    Response.Headers.ETag = ETag.Quote(cached.ETag);
                    return Ok(cached);
                }
            }

            // For cached error responses (400/404/etc), keep returning the stored JSON body
            return new ContentResult { StatusCode = existing.StatusCode, ContentType = "application/json", Content = existing.ResponseBody };
        }

        // Load tracked for update
        var order = await _db.Orders.Include(o => o.LineItems).FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null)
        {
            var errorObj = new { error = "Order not found" };
            var body = JsonSerializer.Serialize(errorObj);
            await SaveIdem(idemKey!, route, 404, body, ct);
            return NotFound(errorObj);
        }

        // ETag / optimistic concurrency via If-Match of RowVersion
        if (!ETag.TryParseIfMatch(ifMatch, out var expected))
            return StatusCode(StatusCodes.Status428PreconditionRequired, new { error = "If-Match header (ETag) is required" });

        if (!order.RowVersion.SequenceEqual(expected))
            return StatusCode(StatusCodes.Status412PreconditionFailed, new { error = "ETag mismatch" });

        if (!OrderStatusRules.IsValidTransition(order.Status, req.NewStatus))
        {
            var errorObj = new { error = "Invalid status transition", from = order.Status, to = req.NewStatus };
            var body = JsonSerializer.Serialize(errorObj);
            await SaveIdem(idemKey!, route, 400, body, ct);
            return BadRequest(errorObj);
        }
        order.BumpRowVersion();
        order.Status = req.NewStatus;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // If rowversion changed between read and write
            return StatusCode(StatusCodes.Status412PreconditionFailed, new { error = "Concurrency conflict" });
        }

        // Re-read for fresh ETag
        var updated = await _db.Orders.AsNoTracking()
            .Include(o => o.LineItems)
            .FirstAsync(o => o.Id == id, ct);

        var resp = ToResponse(updated);

        Response.Headers.ETag = ETag.Quote(resp.ETag);

        var json = JsonSerializer.Serialize(resp);
        await SaveIdem(idemKey!, route, 200, json, ct);

        return Ok(resp);
    }

    private async Task SaveIdem(string key, string route, int statusCode, string body, CancellationToken ct)
    {
        _db.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Key = key,
            Route = route,
            StatusCode = statusCode,
            ResponseBody = body,
            CreatedAtUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }

    private static OrderResponse ToResponse(Order order)
    {
        var etag = ETag.FromRowVersion(order.RowVersion);

        var items = order.LineItems
            .OrderBy(li => li.ProductSku)
            .Select(li => new OrderLineItemResponse(
                li.Id,
                li.ProductSku,
                li.Quantity,
                li.UnitPrice,
                li.Quantity * li.UnitPrice
            ))
            .ToList();

        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.Status,
            order.CreatedAtUtc,
            order.CurrencyCode,
            order.TotalAmount,
            items,
            etag
        );
    }
}
