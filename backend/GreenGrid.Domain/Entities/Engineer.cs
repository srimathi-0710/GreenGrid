using System.ComponentModel.DataAnnotations;

namespace GreenGrid.Domain.Entities;

public class Engineer : BaseEntity
{
    public int UserId { get; set; }

    [Required]
    [MaxLength(40)]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string Specialization { get; set; } = "Residential & Commercial PV";

    [Required]
    [MaxLength(120)]
    public string ServiceLocation { get; set; } = string.Empty;

    public bool IsAvailable { get; set; } = true;

    [Range(1, 25)]
    public int MaxConcurrentInspections { get; set; } = 5;

    [Range(0, 60)]
    public int YearsOfExperience { get; set; } = 3;

    public AppUser User { get; set; } = null!;
    public ICollection<SolarRequest> AssignedRequests { get; set; } = new List<SolarRequest>();
    public ICollection<Inspection> Inspections { get; set; } = new List<Inspection>();
    public ICollection<Installation> Installations { get; set; } = new List<Installation>();
}
