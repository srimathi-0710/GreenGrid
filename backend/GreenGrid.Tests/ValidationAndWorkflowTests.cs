using System.ComponentModel.DataAnnotations;
using GreenGrid.Application.DTOs;
using GreenGrid.Domain.Enums;
using GreenGrid.Domain.Rules;

namespace GreenGrid.Tests;

public class ValidationAndWorkflowTests
{
    private static IList<ValidationResult> ValidateModel(object model)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(model);
        Validator.TryValidateObject(model, context, results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(0.5, false)]
    [InlineData(55, false)]
    [InlineData(1, true)]
    [InlineData(50, true)]
    public void CreateSolarRequestDto_ValidatesCapacityRange(decimal capacityKw, bool shouldBeValid)
    {
        var dto = new CreateSolarRequestDto
        {
            RoofAreaSqFt = 1200,
            CapacityKw = capacityKw,
            Location = "123 Solar Blvd",
            City = "Austin",
            RoofDirection = RoofDirection.South,
            RoofType = "Concrete Flat"
        };

        var errors = ValidateModel(dto);
        Assert.Equal(shouldBeValid, errors.Count == 0);
    }

    [Fact]
    public void CreateSolarQuoteDto_RejectsZeroOrNegativeBaseCost()
    {
        var dto = new CreateSolarQuoteDto
        {
            SolarRequestId = 1,
            BaseInstallationCost = 0m
        };

        var errors = ValidateModel(dto);
        Assert.NotEmpty(errors);
    }

    [Fact]
    public void RegisterRequest_ValidatesEmailAndPhone()
    {
        var dto = new RegisterRequest
        {
            FullName = "Jordan",
            Email = "not-an-email",
            PhoneNumber = "abc",
            Password = "Password123",
            Address = "123 Main St",
            City = "Austin",
            State = "TX",
            PostalCode = "78701"
        };

        var errors = ValidateModel(dto);
        Assert.True(errors.Count >= 2);
    }

    [Fact]
    public void ApplicationWorkflowRules_EnforcesValidStatusTransitions()
    {
        Assert.True(ApplicationWorkflowRules.CanTransition(ApplicationStatus.Draft, ApplicationStatus.Submitted));
        Assert.True(ApplicationWorkflowRules.CanTransition(ApplicationStatus.InspectionCompleted, ApplicationStatus.Approved));
        Assert.True(ApplicationWorkflowRules.CanTransition(ApplicationStatus.QuotationAccepted, ApplicationStatus.Paid));

        Assert.False(ApplicationWorkflowRules.CanTransition(ApplicationStatus.Draft, ApplicationStatus.Paid));
        Assert.False(ApplicationWorkflowRules.CanTransition(ApplicationStatus.Completed, ApplicationStatus.Submitted));
        Assert.False(ApplicationWorkflowRules.CanTransition(ApplicationStatus.Rejected, ApplicationStatus.Approved));
    }
}
