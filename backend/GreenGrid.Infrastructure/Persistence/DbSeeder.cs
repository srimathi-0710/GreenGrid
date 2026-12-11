using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(
        GreenGridDbContext context,
        IPasswordHasher passwordHasher,
        IAiChatService aiChatService,
        CancellationToken cancellationToken = default)
    {
        // Ensure SQL Server scalar function and stored procedure exist
        if (context.Database.IsSqlServer())
        {
            await context.Database.ExecuteSqlRawAsync(SqlObjectsScript.CreateGreenRebateFunctionSql, cancellationToken);
            await context.Database.ExecuteSqlRawAsync(SqlObjectsScript.CreateFullReportStoredProcedureSql, cancellationToken);
        }

        if (!await context.RebateRules.AnyAsync(cancellationToken))
        {
            context.RebateRules.AddRange(
                new RebateRule
                {
                    RuleCode = "GREEN-18",
                    Name = "GreenGrid 18% South-Roof Rebate",
                    Description = "18% Green Rebate for rooftop solar installations >= 5 kW with South-facing roof orientation.",
                    MinCapacityKw = 5m,
                    MaxCapacityKw = 50m,
                    RequiredRoofDirection = RoofDirection.South,
                    RebatePercentage = 18m,
                    FixedSubsidyAmount = 0m,
                    IsActive = true,
                    EffectiveFrom = DateTime.UtcNow.AddDays(-30)
                },
                new RebateRule
                {
                    RuleCode = "COMM-12",
                    Name = "Commercial High-Capacity Solar Incentive",
                    Description = "12% GreenGrid incentive for high-capacity commercial installations >= 15 kW (any orientation).",
                    MinCapacityKw = 15m,
                    MaxCapacityKw = 50m,
                    RequiredRoofDirection = null,
                    RebatePercentage = 12m,
                    FixedSubsidyAmount = 500m,
                    IsActive = true,
                    EffectiveFrom = DateTime.UtcNow.AddDays(-30)
                });
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Users.AnyAsync(cancellationToken))
        {
            var admin = new AppUser
            {
                FullName = "Elena Vance (Admin)",
                Email = "admin@greengrid.solar",
                PhoneNumber = "+1-555-0100",
                PasswordHash = passwordHasher.Hash("Admin@1234"),
                Role = UserRole.Admin,
                IsActive = true
            };

            var staff = new AppUser
            {
                FullName = "Marcus Sterling (Staff)",
                Email = "staff@greengrid.solar",
                PhoneNumber = "+1-555-0101",
                PasswordHash = passwordHasher.Hash("Staff@1234"),
                Role = UserRole.OfficeStaff,
                IsActive = true
            };

            var eng1User = new AppUser
            {
                FullName = "Liam Chen",
                Email = "engineer1@greengrid.solar",
                PhoneNumber = "+1-555-0102",
                PasswordHash = passwordHasher.Hash("Engineer@1234"),
                Role = UserRole.Engineer,
                IsActive = true
            };

            var eng2User = new AppUser
            {
                FullName = "Priya Nair",
                Email = "engineer2@greengrid.solar",
                PhoneNumber = "+1-555-0103",
                PasswordHash = passwordHasher.Hash("Engineer@1234"),
                Role = UserRole.Engineer,
                IsActive = true
            };

            var custUser = new AppUser
            {
                FullName = "Alex Rivera",
                Email = "customer@greengrid.solar",
                PhoneNumber = "+1-555-0104",
                PasswordHash = passwordHasher.Hash("Customer@1234"),
                Role = UserRole.Customer,
                IsActive = true
            };

            context.Users.AddRange(admin, staff, eng1User, eng2User, custUser);
            await context.SaveChangesAsync(cancellationToken);

            var eng1 = new Engineer
            {
                UserId = eng1User.Id,
                EmployeeCode = "ENG-101",
                LicenseNumber = "NABCEP-PV-8842",
                Specialization = "Residential Monocrystalline & Storage",
                ServiceLocation = "Austin",
                IsAvailable = true,
                MaxConcurrentInspections = 6,
                YearsOfExperience = 7
            };

            var eng2 = new Engineer
            {
                UserId = eng2User.Id,
                EmployeeCode = "ENG-102",
                LicenseNumber = "NABCEP-PV-9105",
                Specialization = "High-Capacity & Commercial Rooftop",
                ServiceLocation = "Denver",
                IsAvailable = true,
                MaxConcurrentInspections = 5,
                YearsOfExperience = 9
            };

            var customer = new Customer
            {
                UserId = custUser.Id,
                Address = "742 Evergreen Solar Way",
                City = "Austin",
                State = "TX",
                PostalCode = "78701",
                PropertyType = "Residential",
                UtilityProvider = "Austin Energy"
            };

            context.Engineers.AddRange(eng1, eng2);
            context.Customers.Add(customer);
            await context.SaveChangesAsync(cancellationToken);

            var sampleRequest = new SolarRequest
            {
                ApplicationNumber = "GG-2026-0001",
                CustomerId = customer.Id,
                AssignedEngineerId = eng1.Id,
                RoofAreaSqFt = 1400m,
                CapacityKw = 8.5m,
                Location = "742 Evergreen Solar Way",
                City = "Austin",
                RoofDirection = RoofDirection.South,
                RoofType = "Standing Seam Metal",
                MonthlyElectricityBill = 240m,
                MonthlyConsumptionKwh = 1100m,
                Status = ApplicationStatus.EngineerAllocated,
                Notes = "South-facing unobstructed roof; qualifies for 18% Green Rebate.",
                SubmittedAt = DateTime.UtcNow.AddDays(-2)
            };

            context.SolarRequests.Add(sampleRequest);
            await context.SaveChangesAsync(cancellationToken);
        }

        await aiChatService.EnsureSeedKnowledgeAsync(cancellationToken);
    }
}
