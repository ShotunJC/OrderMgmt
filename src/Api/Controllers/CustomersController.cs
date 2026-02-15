using Api.Contracts;
using Api.Data;
using Api.Domain;
using Api.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Authorize]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomersController(AppDbContext db) => _db = db;
    [Authorize(Policy = "Customers.Write")]
    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create([FromBody] CreateCustomerRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) return BadRequest(new { error = "Name is required" });
        if (string.IsNullOrWhiteSpace(req.Email)) return BadRequest(new { error = "Email is required" });
        if (!SadcRules.IsSadCountry(req.CountryCode))
            return BadRequest(new { error = "Invalid SADC country code", allowed = "See SADC list" });

        var email = req.Email.Trim();

        var exists = await _db.Customers.AsNoTracking().AnyAsync(c => c.Email == email, ct);
        if (exists) return Conflict(new { error = "Customer with this email already exists" });

        var customer = new Customer
        {
            Name = req.Name.Trim(),
            Email = email,
            CountryCode = req.CountryCode.Trim().ToUpperInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, ToResponse(customer));
    }
    [Authorize(Policy = "Customers.Read")]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetById(Guid id, CancellationToken ct)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (customer is null) return NotFound();
        return Ok(ToResponse(customer));
    }
    [Authorize(Policy = "Customers.Read")]
    [HttpGet]
    public async Task<ActionResult<PagedResponse<CustomerResponse>>> List(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 1;
        if (pageSize > 100) pageSize = 100; // requirement :contentReference[oaicite:3]{index=3}

        var q = _db.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(c => c.Name.Contains(s) || c.Email.Contains(s));
        }

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Email, c.CountryCode, c.CreatedAtUtc))
            .ToListAsync(ct);

        return Ok(new PagedResponse<CustomerResponse>(items, page, pageSize, total));
    }

    private static CustomerResponse ToResponse(Customer c)
        => new(c.Id, c.Name, c.Email, c.CountryCode, c.CreatedAtUtc);
}
