using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Services;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace GreenGrid.Tests;

public class SecurityAndOwnershipTests
{
    private static IConfiguration BuildJwtConfig() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:SecretKey"] = "UnitTest-Super-Secret-Key-At-Least-32-Chars!",
            ["JwtSettings:Issuer"] = "GreenGridSolar.API",
            ["JwtSettings:Audience"] = "GreenGridSolar.Client",
            ["JwtSettings:ExpiryMinutes"] = "60"
        })
        .Build();

    [Fact]
    public void JwtTokenGenerator_EmbedsRoleAndUserClaims()
    {
        var generator = new JwtTokenGenerator(BuildJwtConfig());
        var user = new AppUser
        {
            Id = 15,
            FullName = "Elena Vance",
            Email = "admin@greengrid.solar",
            Role = UserRole.Admin
        };

        var (token, expiresAt) = generator.GenerateToken(user, null, null);
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAt > DateTime.UtcNow);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("admin@greengrid.solar", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Admin", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.Equal("15", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
    }

    [Fact]
    public async Task RegisterAsync_AlwaysAssignsCustomerRoleAndHashesPassword()
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var hasher = new BcryptPasswordHasher();
            var jwt = new JwtTokenGenerator(BuildJwtConfig());
            var auth = new AuthService(uow, hasher, jwt, new FakeEmailService());

            var res = await auth.RegisterAsync(new RegisterRequest
            {
                FullName = "Sam Customer",
                Email = "sam@solar.test",
                PhoneNumber = "+1-555-222-3333",
                Password = "StrongPassword123",
                Address = "900 Pine St",
                City = "Denver",
                State = "CO",
                PostalCode = "80202"
            });

            Assert.Equal(UserRole.Customer, res.Role);
            Assert.NotNull(res.CustomerId);
            var stored = ctx.Users.Single(u => u.Email == "sam@solar.test");
            Assert.NotEqual("StrongPassword123", stored.PasswordHash);
            Assert.True(hasher.Verify("StrongPassword123", stored.PasswordHash));
        }
    }

    [Fact]
    public async Task GetApplicationById_PreventsCrossCustomerAccess()
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var userA = new AppUser { Id = 1, FullName = "Cust A", Email = "a@test.com", PasswordHash = "x", Role = UserRole.Customer };
            var userB = new AppUser { Id = 2, FullName = "Cust B", Email = "b@test.com", PasswordHash = "x", Role = UserRole.Customer };
            var custA = new Customer { Id = 10, UserId = 1, User = userA, Address = "1 A St", City = "Austin", State = "TX", PostalCode = "78701" };
            var custB = new Customer { Id = 11, UserId = 2, User = userB, Address = "2 B St", City = "Austin", State = "TX", PostalCode = "78702" };
            var reqA = new SolarRequest { Id = 100, ApplicationNumber = "GG-2026-0100", CustomerId = 10, Customer = custA, RoofAreaSqFt = 1000, CapacityKw = 6, Location = "1 A St", City = "Austin", RoofDirection = RoofDirection.South };

            ctx.AddRange(userA, userB, custA, custB, reqA);
            await ctx.SaveChangesAsync();

            var email = new FakeEmailService();
            var pipeline = new PostApprovalPipeline(uow, email, NullLogger<PostApprovalPipeline>.Instance);
            var service = new SolarApplicationService(uow, pipeline, email);

            var owned = await service.GetApplicationByIdAsync(100, 1, UserRole.Customer);
            Assert.Equal("GG-2026-0100", owned.ApplicationNumber);

            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                service.GetApplicationByIdAsync(100, 2, UserRole.Customer));
        }
    }
}
