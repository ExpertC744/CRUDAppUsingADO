using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

public class EventRegistrationSaveDto
{
    [Required]
    public int EventId { get; set; }

    [Required]
    public string RegistrationType { get; set; } = "Individual";

    public int? DomainId { get; set; }

    public string? GroupName { get; set; }

    public string? TeamLeadName { get; set; }

    [Range(1, 100)]
    public int TotalParticipants { get; set; } = 1;

    [Range(0, 9999999)]
    public decimal TotalAmount { get; set; }

    public string? UTRNumber { get; set; }

    public string? PaymentMode { get; set; }

    public IFormFile? PaymentReceipt { get; set; }
}