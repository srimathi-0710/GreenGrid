using System.ComponentModel.DataAnnotations;

namespace GreenGrid.Domain.Entities;

public class Customer : BaseEntity
{
    public int UserId { get; set; }

    [Required]
    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string State { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string PostalCode { get; set; } = string.Empty;

    [StringLength(60)]
    public string PropertyType { get; set; } = "Residential";

    [StringLength(120)]
    public string UtilityProvider { get; set; } = "GridPower";

    public AppUser User { get; set; } = null!;
    public ICollection<SolarRequest> SolarRequests { get; set; } = new List<SolarRequest>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
