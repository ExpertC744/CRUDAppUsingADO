using System.ComponentModel.DataAnnotations;

namespace CRUDAppUsingADO.Models
{
    public class FeedbackOfEventSubmitDto
    {
        [Required]
        public int EventId { get; set; }

        [Required]
        [StringLength(300)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(300)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(40)]
        public string Mobile { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Feedback { get; set; } = string.Empty;
    }

    public class FeedbackOfEventApprovalDto
    {
        public bool IsApproved { get; set; }
    }

    public class FeedbackOfEventDto
    {
        public int FeedbackId { get; set; }
        public int EventId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string Feedback { get; set; } = string.Empty;
        public bool IsApproved { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? EventTitle { get; set; }
    }
}