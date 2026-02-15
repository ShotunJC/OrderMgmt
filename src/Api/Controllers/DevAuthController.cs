using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Api.Controllers;

[ApiController]
[Route("api/dev/auth")]
public class DevAuthController : ControllerBase
{
    private readonly IConfiguration _cfg;
    public DevAuthController(IConfiguration cfg) => _cfg = cfg;

    [HttpGet("/whoami")]
    public IActionResult WhoAmI()
        => Ok(User.Claims.Select(c => new { c.Type, c.Value }));

    [HttpPost("token")]
    public IActionResult Token([FromQuery] string role = "Orders.Admin")
    {
        var jwt = _cfg.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!));

        var roleClaimType = jwt["RoleClaimType"] ?? "roles";

        var claims = new List<Claim>
        {
            new("name", "Dev User"),
        
            // Entra-style
            new(roleClaimType, role),
        
            // ASP.NET standard
            new(ClaimTypes.Role, role)
        };

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token) });
    }
}
