
using System.ComponentModel.DataAnnotations;

namespace CRUDAppUsingADO.Models;

public class EventSurveyFeedbackDto
{
    [Required]
    [Range(1, int.MaxValue)]
    public int EventId { get; set; }

    [Required]
    [StringLength(200)]
    public string FullName { get; set; } = "";

    [Required]
    [EmailAddress]
    [StringLength(320)]
    public string Email { get; set; } = "";

    [Required]
    [StringLength(20)]
    public string Mobile { get; set; } = "";

    [Range(1, 5)]
    public int Q1OverallRating { get; set; }

    [Range(1, 5)]
    public int Q2ContentRating { get; set; }

    [Required]
    public string Q3HearAboutEvent { get; set; } = "";

    [Required]
    public string Q4EventDuration { get; set; } = "";

    [Required]
    public string Q5FutureEvents { get; set; } = "";
}
