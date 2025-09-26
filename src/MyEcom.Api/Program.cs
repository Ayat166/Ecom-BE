using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MyEcom.Application;
using MyEcom.Infrastructure;
using MyEcom.Persistence;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ----------------------
// Services Registration
// ----------------------
builder.Services.AddApplication();
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();

// ----------------------
// Swagger with JWT support
// ----------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token like: Bearer {your token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ----------------------
// JWT Authentication - CORRECTED VERSION
// ----------------------
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // Get configuration INSIDE the delegate
    var jwtKey = builder.Configuration["Jwt:Secret"]
                 ?? throw new InvalidOperationException("JWT Secret is missing from configuration");
    var jwtIssuer = builder.Configuration["Jwt:Issuer"]
                    ?? throw new InvalidOperationException("JWT Issuer is missing from configuration");
    var jwtAudience = builder.Configuration["Jwt:Audience"]
                      ?? throw new InvalidOperationException("JWT Audience is missing from configuration");

    Console.WriteLine($"JWT Configuration:");
    Console.WriteLine($"- Issuer: {jwtIssuer}");
    Console.WriteLine($"- Audience: {jwtAudience}");
    Console.WriteLine($"- Key Length: {jwtKey.Length}");

    options.TokenValidationParameters = new TokenValidationParameters
    {
        // Validation settings
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        // Valid parameters
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

        // Important: Set clock skew to zero to avoid timing issues
        ClockSkew = TimeSpan.Zero,

        // Additional security settings
        RequireExpirationTime = true,
        RequireSignedTokens = true
    };

    // Enhanced logging for debugging
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine($"=== AUTHENTICATION FAILED ===");
            Console.WriteLine($"Exception: {context.Exception.Message}");
            Console.WriteLine($"Exception Type: {context.Exception.GetType().Name}");
            if (context.Exception is SecurityTokenInvalidIssuerException)
                Console.WriteLine("Issue: Invalid Issuer");
            else if (context.Exception is SecurityTokenInvalidAudienceException)
                Console.WriteLine("Issue: Invalid Audience");
            else if (context.Exception is SecurityTokenExpiredException)
                Console.WriteLine("Issue: Token Expired");
            else if (context.Exception is SecurityTokenInvalidSignatureException)
                Console.WriteLine("Issue: Invalid Signature");
            else if (context.Exception is SecurityTokenValidationException)
                Console.WriteLine("Issue: General Validation Error");
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            Console.WriteLine("=== TOKEN VALIDATED SUCCESSFULLY ===");
            var userId = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var username = context.Principal?.FindFirst(ClaimTypes.Name)?.Value;
            Console.WriteLine($"User: {username} (ID: {userId})");
            return Task.CompletedTask;
        },
        OnChallenge = context =>
        {
            Console.WriteLine($"=== CHALLENGE ISSUED ===");
            Console.WriteLine($"Error: {context.Error}");
            Console.WriteLine($"Description: {context.ErrorDescription}");
            return Task.CompletedTask;
        },
        OnMessageReceived = context =>
        {
            Console.WriteLine($"=== TOKEN RECEIVED ===");
            Console.WriteLine($"Token: {context.Token?.Substring(0, Math.Min(50, context.Token?.Length ?? 0))}...");
            Console.WriteLine($"Request Path: {context.Request.Path}");
            return Task.CompletedTask;
        }
    };
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});


var app = builder.Build();

// ----------------------
// Middleware
// ----------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseStaticFiles();
app.UseCors("AllowAll");
app.UseHttpsRedirection();

// CRITICAL: Correct order
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Test endpoint
app.MapGet("/config-test", () =>
{
    var config = new
    {
        JwtSecret = app.Configuration["Jwt:Secret"]?[..10] + "...",
        JwtIssuer = app.Configuration["Jwt:Issuer"],
        JwtAudience = app.Configuration["Jwt:Audience"],
        HasSecret = !string.IsNullOrEmpty(app.Configuration["Jwt:Secret"]),
        SecretLength = app.Configuration["Jwt:Secret"]?.Length ?? 0
    };
    return config;
});

// Simple test endpoint that doesn't require auth
app.MapGet("/public-test", () => new { message = "This is a public endpoint" });

// Test endpoint that requires auth
app.MapGet("/protected-test", () => new { message = "This is a protected endpoint" })
   .RequireAuthorization();

app.Run();

// Expose the Program type for integration tests (WebApplicationFactory needs it)
public partial class Program { }