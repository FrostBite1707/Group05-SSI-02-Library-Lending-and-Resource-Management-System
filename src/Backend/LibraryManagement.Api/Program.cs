using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LibraryManagement.Data;
using LibraryManagement.DTOs;
using LibraryManagement.Middleware;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddDbContext<LibraryDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IReaderService, ReaderService>();
builder.Services.AddScoped<ICirculationService, CirculationService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IXmlCatalogService, XmlCatalogService>();
builder.Services.AddScoped<IReportService, ReportService>();

var jwtSection = builder.Configuration.GetSection("Jwt");
var secretKey = JwtTokenService.ResolveSecret(builder.Configuration);

var corsOriginsArray = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
var corsOriginsRaw = builder.Configuration["Cors:AllowedOrigins"];
var allowedOrigins = (corsOriginsArray is { Length: > 0 }
        ? corsOriginsArray
        : (corsOriginsRaw ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (allowedOrigins.Length == 0)
{
    allowedOrigins = ["http://localhost:3000", "http://localhost:5000", "http://localhost:5200"];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCors", policy =>
    {
        if (allowedOrigins.Contains("*"))
        {
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }
    });
});

var errorJsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"] ?? "LibraryManagementApi",
            ValidAudience = jwtSection["Audience"] ?? "LibraryManagementClient",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";

                var error = new ErrorResponse
                {
                    Timestamp = DateTime.UtcNow,
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Unauthorized",
                    Code = "UNAUTHORIZED",
                    Detail = "Authentication is required or the access token is invalid.",
                    Path = context.Request.Path.Value ?? string.Empty
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(error, errorJsonOptions));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";

                var error = new ErrorResponse
                {
                    Timestamp = DateTime.UtcNow,
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Forbidden",
                    Code = "FORBIDDEN",
                    Detail = "You do not have permission to perform this action.",
                    Path = context.Request.Path.Value ?? string.Empty
                };

                await context.Response.WriteAsync(JsonSerializer.Serialize(error, errorJsonOptions));
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var fieldErrors = context.ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .SelectMany(kvp => kvp.Value!.Errors.Select(err => new FieldError
                {
                    Field = string.IsNullOrEmpty(kvp.Key)
                        ? "request"
                        : char.ToLowerInvariant(kvp.Key[0]) + kvp.Key[1..],
                    Message = string.IsNullOrWhiteSpace(err.ErrorMessage)
                        ? "Invalid value."
                        : err.ErrorMessage
                }))
                .ToArray();

            var errorResponse = new ErrorResponse
            {
                Timestamp = DateTime.UtcNow,
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Failed",
                Code = "VALIDATION_FAILED",
                Detail = "One or more validation errors occurred.",
                Path = context.HttpContext.Request.Path.Value ?? string.Empty,
                Errors = fieldErrors
            };

            return new BadRequestObjectResult(errorResponse);
        };
    });

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Library Lending & Resource Management API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT Bearer token."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseCors("DefaultCors");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

async Task<IResult> CheckHealthAsync(LibraryDbContext db, CancellationToken ct)
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync(ct);
        return canConnect
            ? Results.Ok(new { status = "Healthy", database = "Connected", timestamp = DateTime.UtcNow })
            : Results.Json(
                new { status = "Unhealthy", database = "Disconnected", timestamp = DateTime.UtcNow },
                statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch
    {
        return Results.Json(
            new { status = "Unhealthy", database = "Error", timestamp = DateTime.UtcNow },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}

app.MapGet("/health", CheckHealthAsync).AllowAnonymous();
app.MapGet("/api/health", CheckHealthAsync).AllowAnonymous();

await DbSeeder.SeedAsync(app.Services, app.Logger);

app.Run();
