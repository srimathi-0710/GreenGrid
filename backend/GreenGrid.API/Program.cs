using System.Text;git --version
using System.Text.Json.Serialization;
using GreenGrid.API.Middleware;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Enums;
using GreenGrid.Infrastructure;
using GreenGrid.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GreenGrid Solar Management API",
        Version = "v1",
        Description = "Rooftop Subsidy, Inspection Tracker, Payment, and Gemini RAG AI Assistant API"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token (without 'Bearer ' prefix)."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

builder.Services.AddGreenGridInfrastructure(builder.Configuration);

// JWT Authentication
var jwtSecret = Environment.GetEnvironmentVariable("GREENGRID_JWT_SECRET")
    ?? builder.Configuration["JwtSettings:SecretKey"];

if (string.IsNullOrWhiteSpace(jwtSecret))
{
    throw new InvalidOperationException("JwtSettings:SecretKey or GREENGRID_JWT_SECRET must be configured (use dotnet user-secrets for local dev).");
}

var issuer = builder.Configuration["JwtSettings:Issuer"] ?? "GreenGridSolar.API";
var audience = builder.Configuration["JwtSettings:Audience"] ?? "GreenGridSolar.Client";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole(nameof(UserRole.Admin)))
    .AddPolicy("StaffOrAdmin", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.OfficeStaff)))
    .AddPolicy("EngineerOrAbove", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.OfficeStaff), nameof(UserRole.Engineer)))
    .AddPolicy("CustomerOnly", policy => policy.RequireRole(nameof(UserRole.Customer)));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("GreenGridCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.UseCors("GreenGridCors");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/api", () => Results.Ok(new
{
    service = "GreenGrid Solar Management API",
    status = "Running",
    swagger = "/swagger"
})).ExcludeFromDescription();

// Migrate and seed database on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GreenGridDbContext>();
    if (db.Database.IsSqlServer())
    {
        await db.Database.MigrateAsync();
    }
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    var aiChat = scope.ServiceProvider.GetRequiredService<IAiChatService>();
    await DbSeeder.SeedAsync(db, hasher, aiChat);
}

app.Run();
