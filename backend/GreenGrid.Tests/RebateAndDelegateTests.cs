using GreenGrid.Application.Services;
using GreenGrid.Domain.Delegates;
using GreenGrid.Domain.Entities;
using GreenGrid.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace GreenGrid.Tests;

public class RebateAndDelegateTests
{
    [Theory]
    [InlineData(5.0, RoofDirection.South, 10000, true, 18, 1800)]
    [InlineData(8.5, RoofDirection.South, 15000, true, 18, 2700)]
    [InlineData(4.5, RoofDirection.South, 10000, false, 0, 0)]
    [InlineData(7.0, RoofDirection.North, 10000, false, 0, 0)]
    [InlineData(7.0, RoofDirection.East, 10000, false, 0, 0)]
    public async Task EvaluateRebateAsync_AppliesCustomDelegateAndFuncEligibilityRules(
        decimal capacityKw,
        RoofDirection roofDirection,
        decimal grossCost,
        bool expectedEligible,
        decimal expectedPct,
        decimal expectedAmount)
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var service = new RebateCalculationService(uow);
            var (result, _) = await service.EvaluateRebateAsync(capacityKw, roofDirection, grossCost);

            Assert.Equal(expectedEligible, result.IsEligible);
            Assert.Equal(expectedPct, result.RebatePercentage);
            Assert.Equal(expectedAmount, result.RebateAmount);
        }
    }

    [Fact]
    public void EvaluateWithCustomDelegate_UsesProvidedFuncAndCustomDelegate()
    {
        var (_, uow) = TestDbHelper.CreateInMemory();
        var service = new RebateCalculationService(uow);

        Func<decimal, RoofDirection, bool> customFunc = (cap, dir) => cap >= 10m && dir == RoofDirection.Flat;
        SolarRebateCalculatorDelegate customCalc = (cap, dir, gross) =>
            new RebateEvaluationResult(true, 22m, Math.Round(gross * 0.22m, 2), "FLAT-22", "Custom flat-roof tier");

        var eligible = service.EvaluateWithCustomDelegate(12m, RoofDirection.Flat, 10000m, customCalc, customFunc);
        var ineligible = service.EvaluateWithCustomDelegate(6m, RoofDirection.Flat, 10000m, customCalc, customFunc);

        Assert.True(eligible.IsEligible);
        Assert.Equal(2200m, eligible.RebateAmount);
        Assert.False(ineligible.IsEligible);
        Assert.Equal(0m, ineligible.RebateAmount);
    }

    [Fact]
    public async Task PostApprovalPipeline_ExecutesMulticastHandlersAndAction()
    {
        var (ctx, uow) = TestDbHelper.CreateInMemory();
        await using (ctx)
        {
            var emailService = new FakeEmailService();
            var pipeline = new PostApprovalPipeline(uow, emailService, NullLogger<PostApprovalPipeline>.Instance);

            var approvalCtx = new ApprovalEventContext(
                SolarRequestId: 42,
                ApplicationNumber: "GG-2026-0042",
                CustomerUserId: 7,
                CustomerEmail: "homeowner@greengrid.solar",
                CustomerName: "Alex Rivera",
                ApprovedByUserId: 1,
                ApprovedByEmail: "admin@greengrid.solar",
                CapacityKw: 8m,
                OccurredAtUtc: DateTime.UtcNow);

            pipeline.LogStatusTransition("GG-2026-0042", ApplicationStatus.InspectionCompleted, ApplicationStatus.Approved);
            pipeline.ExecutePostApprovalActions(approvalCtx);
            await uow.SaveChangesAsync();

            Assert.Single(emailService.SentEmails);
            Assert.Contains("GG-2026-0042", emailService.SentEmails[0].Subject);
            Assert.Single(ctx.Notifications);
            Assert.Single(ctx.AuditLogs);
            Assert.Equal("ApproveSolarApplication", ctx.AuditLogs.First().Action);
        }
    }
}
