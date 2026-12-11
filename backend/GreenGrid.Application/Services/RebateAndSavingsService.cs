using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using GreenGrid.Domain.Delegates;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GreenGrid.Application.Services;

public class RebateCalculationService : IRebateCalculationService
{
    private readonly IUnitOfWork _unitOfWork;

    // Func<> dynamically evaluates Green Rebate eligibility per business policy.
    public static readonly Func<decimal, RoofDirection, bool> DefaultEligibilityPredicate =
        (capacityKw, roofDirection) => capacityKw >= 5m && roofDirection == RoofDirection.South;

    // Custom delegate calculates the rebate breakdown.
    public static readonly SolarRebateCalculatorDelegate DefaultGreenRebateCalculator =
        (capacityKw, roofDirection, grossCost) =>
        {
            if (grossCost <= 0)
            {
                return new RebateEvaluationResult(false, 0m, 0m, "GREEN-18", "Gross installation cost must be positive.");
            }

            if (DefaultEligibilityPredicate(capacityKw, roofDirection))
            {
                const decimal pct = 18m;
                var amount = Math.Round(grossCost * (pct / 100m), 2, MidpointRounding.AwayFromZero);
                return new RebateEvaluationResult(
                    true,
                    pct,
                    amount,
                    "GREEN-18",
                    "Eligible for 18% GreenGrid Solar Rebate (>= 5 kW & South-facing roof).");
            }

            return new RebateEvaluationResult(
                false,
                0m,
                0m,
                "STANDARD",
                "Does not meet GreenGrid 18% Green Rebate criteria (requires >= 5 kW and South-facing roof).");
        };

    public RebateCalculationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<(RebateEvaluationResult Result, int? RuleId)> EvaluateRebateAsync(
        decimal capacityKw,
        RoofDirection roofDirection,
        decimal grossInstallationCost,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var activeRules = await _unitOfWork.RebateRules.Query()
            .AsNoTracking()
            .Where(r => r.IsActive && r.EffectiveFrom <= now && (r.EffectiveTo == null || r.EffectiveTo >= now))
            .OrderByDescending(r => r.RebatePercentage)
            .ToListAsync(cancellationToken);

        foreach (var rule in activeRules)
        {
            // Build dynamic Func<> from persisted RebateRule configuration
            Func<decimal, RoofDirection, bool> dynamicRulePredicate = (cap, dir) =>
                cap >= rule.MinCapacityKw &&
                cap <= rule.MaxCapacityKw &&
                (!rule.RequiredRoofDirection.HasValue || dir == rule.RequiredRoofDirection.Value);

            SolarRebateCalculatorDelegate ruleCalculator = (cap, dir, gross) =>
            {
                if (!dynamicRulePredicate(cap, dir) || gross <= 0)
                {
                    return new RebateEvaluationResult(false, 0m, 0m, rule.RuleCode, "Criteria not met.");
                }

                var pctAmount = Math.Round(gross * (rule.RebatePercentage / 100m), 2, MidpointRounding.AwayFromZero);
                var totalRebate = Math.Min(gross, pctAmount + rule.FixedSubsidyAmount);
                return new RebateEvaluationResult(
                    true,
                    rule.RebatePercentage,
                    totalRebate,
                    rule.RuleCode,
                    $"Eligible under rule {rule.Name} ({rule.RebatePercentage}% + ${rule.FixedSubsidyAmount:F0}).");
            };

            var evaluated = EvaluateWithCustomDelegate(
                capacityKw,
                roofDirection,
                grossInstallationCost,
                ruleCalculator,
                dynamicRulePredicate);

            if (evaluated.IsEligible)
            {
                return (evaluated, rule.Id);
            }
        }

        // Fallback to built-in GreenGrid 18% delegate policy
        var defaultResult = EvaluateWithCustomDelegate(
            capacityKw,
            roofDirection,
            grossInstallationCost,
            DefaultGreenRebateCalculator,
            DefaultEligibilityPredicate);

        return (defaultResult, null);
    }

    public RebateEvaluationResult EvaluateWithCustomDelegate(
        decimal capacityKw,
        RoofDirection roofDirection,
        decimal grossInstallationCost,
        SolarRebateCalculatorDelegate calculator,
        Func<decimal, RoofDirection, bool> eligibilityPredicate)
    {
        ArgumentNullException.ThrowIfNull(calculator);
        ArgumentNullException.ThrowIfNull(eligibilityPredicate);

        if (!eligibilityPredicate(capacityKw, roofDirection))
        {
            return new RebateEvaluationResult(
                false,
                0m,
                0m,
                "NONE",
                "Application does not satisfy the dynamic rebate eligibility predicate.");
        }

        return calculator(capacityKw, roofDirection, grossInstallationCost);
    }
}

public class SolarSavingsService : ISolarSavingsService
{
    public SolarSavingsPredictionResponse PredictSavings(SolarSavingsPredictionRequest request)
    {
        // Solar generation factor varies by roof orientation
        var orientationEfficiency = request.RoofDirection switch
        {
            RoofDirection.South => 1.00m,
            RoofDirection.SouthEast or RoofDirection.SouthWest => 0.94m,
            RoofDirection.Flat => 0.92m,
            RoofDirection.East or RoofDirection.West => 0.85m,
            RoofDirection.North => 0.72m,
            _ => 0.85m
        };

        // ~125 kWh per kW per month baseline adjusted by orientation
        var monthlyGeneration = Math.Round(request.CapacityKw * 125m * orientationEfficiency, 2);
        var annualGeneration = Math.Round(monthlyGeneration * 12m, 2);

        // Savings capped by realistic offset up to 110% (net metering credit)
        var effectiveMonthlyOffsetKwh = Math.Min(monthlyGeneration, request.MonthlyConsumptionKwh * 1.05m);
        var monthlySavings = Math.Round(effectiveMonthlyOffsetKwh * request.TariffPerKwh, 2);
        var annualSavings = Math.Round(monthlySavings * 12m, 2);

        var grossCost = Math.Round(request.CapacityKw * 1650m, 2);
        var rebate = RebateCalculationService.DefaultGreenRebateCalculator(
            request.CapacityKw,
            request.RoofDirection,
            grossCost);

        var netCost = Math.Max(0m, grossCost - rebate.RebateAmount);
        var paybackYears = annualSavings > 0m ? Math.Round(netCost / annualSavings, 2) : 0m;
        var annualCo2OffsetKg = Math.Round(annualGeneration * 0.709m, 2);

        return new SolarSavingsPredictionResponse
        {
            CapacityKw = request.CapacityKw,
            EstimatedMonthlyGenerationKwh = monthlyGeneration,
            EstimatedAnnualGenerationKwh = annualGeneration,
            EstimatedMonthlySavings = monthlySavings,
            EstimatedAnnualSavings = annualSavings,
            EstimatedGrossCost = grossCost,
            EstimatedGreenRebate = rebate.RebateAmount,
            EstimatedNetCost = netCost,
            EstimatedPaybackYears = paybackYears,
            AnnualCo2OffsetKg = annualCo2OffsetKg
        };
    }
}
