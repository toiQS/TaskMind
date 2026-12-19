using System.ComponentModel.DataAnnotations;

namespace TaskMind.ApplicationLayer.Models.Organizations;

/// <summary>Requested completion or cancellation state for a company appointment.</summary>
public sealed record CompanyAppointmentStatusRequest
{
    [Required, StringLength(20)]
    public required string Status { get; init; }
}
