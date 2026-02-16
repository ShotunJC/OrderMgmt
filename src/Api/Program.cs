using Api.Data;
using Api.Messaging;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
using System.Text;
using Api.Auth;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
var jwt = builder.Configuration.GetSection("Jwt");
var signingKey = jwt["SigningKey"]!;

builder.Services
  .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(o =>
  {
      o.TokenValidationParameters = new TokenValidationParameters
      {
          ValidateIssuer = true,
          ValidIssuer = jwt["Issuer"],
          ValidateAudience = true,
          ValidAudience = jwt["Audience"],
          ValidateIssuerSigningKey = true,
          IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
          ValidateLifetime = true,
          ClockSkew = TimeSpan.FromMinutes(2),

          RoleClaimType = ClaimTypes.Role,
          NameClaimType = "name"
      };
  });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Orders.Read", p => p.Requirements.Add(new PermissionRequirement("Orders.Read")));
    options.AddPolicy("Orders.Write", p => p.Requirements.Add(new PermissionRequirement("Orders.Write")));
    options.AddPolicy("Orders.Admin", p => p.Requirements.Add(new PermissionRequirement("Orders.Admin")));

    options.AddPolicy("Customers.Read", p => p.Requirements.Add(new PermissionRequirement("Customers.Read")));
    options.AddPolicy("Customers.Write", p => p.Requirements.Add(new PermissionRequirement("Customers.Write")));
});

builder.Services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
const string BearerScheme = "Bearer";

builder.Services.AddSwaggerGen(c =>
{

    c.SwaggerDoc("v1", new OpenApiInfo { Title = "OrderMgmt API", Version = "v1" });

    c.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Please enter into field the word 'Bearer' followed by a space and the JWT value",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = BearerScheme
    });

    c.AddSecurityRequirement((document) => new OpenApiSecurityRequirement()
    {
        [new OpenApiSecuritySchemeReference(BearerScheme, document)] = []
    });
});

builder.Services.AddSingleton<IEventPublisher, RabbitPublisher>();
builder.Services.AddSingleton<IRabbitHealth, RabbitHealth>();

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

if (!app.Environment.IsEnvironment("Test"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Seed:Enabled"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await SeedData.EnsureSeededAsync(db, orderCount: 1000);
}


await app.RunAsync();

public partial class Program { } // for integration tests later
