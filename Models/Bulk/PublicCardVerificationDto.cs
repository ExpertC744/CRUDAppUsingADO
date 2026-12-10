namespace CRUDAppUsingADO.Models.Bulk;

public sealed class PublicCardVerificationDto
{
    public Guid JobId { get; set; }
    public long RecipientId { get; set; }
    public string FullName { get; set; } = "";
    public string? VerificationId { get; set; }
    public string? Text1 { get; set; }
    public string? Text2 { get; set; }
    public string? Text3 { get; set; }
    public string? Text4 { get; set; }
    public string CertificateName { get; set; } = "";
    public string? TemplateName { get; set; }
    public string? GeneratedImagePath { get; set; }
    public DateTime? IssueDate { get; set; }
}