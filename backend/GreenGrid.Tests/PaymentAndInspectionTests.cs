using GreenGrid.Application.Common;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Services;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using GreenGrid.Infrastructure.Payments;
using Microsoft.Extensions.Logging.Abstractions;

namespace GreenGrid.Tests;

public class PaymentAndInspectionTests
{
    [Fact]
    public async Task AllocateEngineerAsync_AutoAllocatesMatchingCityAndLowestWorkload()
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var cu = new AppUser { Id = 1, FullName = "Cust", Email = "c@test.com", PasswordHash = "x", Role = UserRole.Customer };
            var e1u = new AppUser { Id = 2, FullName = "Eng Denver", Email = "e1@test.com", PasswordHash = "x", Role = UserRole.Engineer };
            var e2u = new AppUser { Id = 3, FullName = "Eng Austin", Email = "e2@test.com", PasswordHash = "x", Role = UserRole.Engineer };

            var cust = new Customer { Id = 10, UserId = 1, User = cu, Address = "Addr", City = "Austin", State = "TX", PostalCode = "78701" };
            var engDenver = new Engineer { Id = 20, UserId = 2, User = e1u, EmployeeCode = "ENG-DEN", LicenseNumber = "L1", ServiceLocation = "Denver", IsAvailable = true, MaxConcurrentInspections = 5 };
            var engAustin = new Engineer { Id = 21, UserId = 3, User = e2u, EmployeeCode = "ENG-AUS", LicenseNumber = "L2", ServiceLocation = "Austin", IsAvailable = true, MaxConcurrentInspections = 5 };
            var req = new SolarRequest { Id = 100, ApplicationNumber = "GG-2026-0010", CustomerId = 10, Customer = cust, RoofAreaSqFt = 1200, CapacityKw = 7, Location = "Addr", City = "Austin", RoofDirection = RoofDirection.South, Status = ApplicationStatus.Submitted };

            ctx.AddRange(cu, e1u, e2u, cust, engDenver, engAustin, req);
            await ctx.SaveChangesAsync();

            var email = new FakeEmailService();
            var pipeline = new PostApprovalPipeline(uow, email, NullLogger<PostApprovalPipeline>.Instance);
            var appService = new SolarApplicationService(uow, pipeline, email);

            var allocated = await appService.AllocateEngineerAsync(new AllocateEngineerDto { SolarRequestId = 100, AutoAllocate = true }, actorUserId: 99);
            Assert.Equal(21, allocated.AssignedEngineerId);
            Assert.Equal("ENG-AUS", allocated.AssignedEngineerCode);
        }
    }

    [Fact]
    public async Task ScheduleInspectionAsync_RejectsConflictingTimeSlot()
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var cu = new AppUser { Id = 1, FullName = "Cust", Email = "c@test.com", PasswordHash = "x", Role = UserRole.Customer };
            var eu = new AppUser { Id = 2, FullName = "Eng", Email = "e@test.com", PasswordHash = "x", Role = UserRole.Engineer };
            var cust = new Customer { Id = 10, UserId = 1, User = cu, Address = "Addr", City = "Austin", State = "TX", PostalCode = "78701" };
            var eng = new Engineer { Id = 20, UserId = 2, User = eu, EmployeeCode = "ENG-1", LicenseNumber = "L1", ServiceLocation = "Austin", IsAvailable = true };
            var req1 = new SolarRequest { Id = 100, ApplicationNumber = "GG-1", CustomerId = 10, Customer = cust, RoofAreaSqFt = 1000, CapacityKw = 5, Location = "A", City = "Austin", Status = ApplicationStatus.EngineerAllocated };
            var req2 = new SolarRequest { Id = 101, ApplicationNumber = "GG-2", CustomerId = 10, Customer = cust, RoofAreaSqFt = 1000, CapacityKw = 6, Location = "B", City = "Austin", Status = ApplicationStatus.EngineerAllocated };

            ctx.AddRange(cu, eu, cust, eng, req1, req2);
            await ctx.SaveChangesAsync();

            var email = new FakeEmailService();
            var pipeline = new PostApprovalPipeline(uow, email, NullLogger<PostApprovalPipeline>.Instance);
            var inspService = new InspectionService(uow, pipeline, email);

            var date = DateTime.UtcNow.Date.AddDays(2);
            await inspService.ScheduleInspectionAsync(new ScheduleInspectionDto
            {
                SolarRequestId = 100,
                EngineerId = 20,
                ScheduledDate = date,
                ScheduledTimeSlot = "10:00-12:00"
            }, 1);

            await Assert.ThrowsAsync<ConflictException>(() =>
                inspService.ScheduleInspectionAsync(new ScheduleInspectionDto
                {
                    SolarRequestId = 101,
                    EngineerId = 20,
                    ScheduledDate = date,
                    ScheduledTimeSlot = "10:00-12:00"
                }, 1));
        }
    }

    [Fact]
    public async Task ProcessPaymentAsync_EnforcesQuoteApprovalAndIdempotency()
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var cu = new AppUser { Id = 1, FullName = "Cust", Email = "c@test.com", PasswordHash = "x", Role = UserRole.Customer };
            var cust = new Customer { Id = 10, UserId = 1, User = cu, Address = "Addr", City = "Austin", State = "TX", PostalCode = "78701" };
            var req = new SolarRequest { Id = 100, ApplicationNumber = "GG-1", CustomerId = 10, Customer = cust, RoofAreaSqFt = 1000, CapacityKw = 6, Location = "A", City = "Austin", Status = ApplicationStatus.QuotationGenerated };
            var quote = new SolarQuote
            {
                Id = 50,
                QuoteNumber = "Q-2026-0050",
                SolarRequestId = 100,
                SolarRequest = req,
                BaseInstallationCost = 8000,
                GrossTotal = 10000,
                GreenRebatePercentage = 18,
                GreenRebateAmount = 1800,
                FinalPayableAmount = 8200,
                Status = QuoteStatus.PendingCustomerApproval
            };

            ctx.AddRange(cu, cust, req, quote);
            await ctx.SaveChangesAsync();

            var email = new FakeEmailService();
            var pipeline = new PostApprovalPipeline(uow, email, NullLogger<PostApprovalPipeline>.Instance);
            var gateway = new DummyPaymentGateway(NullLogger<DummyPaymentGateway>.Instance);
            var paymentService = new PaymentService(uow, gateway, pipeline, email);

            // Unapproved quote must fail
            await Assert.ThrowsAsync<BusinessValidationException>(() =>
                paymentService.ProcessPaymentAsync(1, new InitiatePaymentDto
                {
                    SolarQuoteId = 50,
                    PaymentMethod = "SimulatedCard",
                    IdempotencyKey = "IDEMP-KEY-123456"
                }));

            // Approve quote and pay twice with same idempotency key
            quote.Status = QuoteStatus.Approved;
            await ctx.SaveChangesAsync();

            var first = await paymentService.ProcessPaymentAsync(1, new InitiatePaymentDto
            {
                SolarQuoteId = 50,
                PaymentMethod = "SimulatedCard",
                IdempotencyKey = "IDEMP-KEY-123456"
            });

            var duplicate = await paymentService.ProcessPaymentAsync(1, new InitiatePaymentDto
            {
                SolarQuoteId = 50,
                PaymentMethod = "SimulatedCard",
                IdempotencyKey = "IDEMP-KEY-123456"
            });

            Assert.Equal(PaymentStatus.Succeeded, first.Status);
            Assert.Equal(8200m, first.Amount);
            Assert.Equal(first.PaymentReference, duplicate.PaymentReference);
            Assert.Single(ctx.Payments);
        }
    }
}
