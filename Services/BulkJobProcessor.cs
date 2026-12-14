
using CRUDAppUsingADO.DataAccess;
using CRUDAppUsingADO.Models.Bulk;
using System.Text;

namespace CRUDAppUsingADO.Services;

public sealed class BulkJobProcessor
{
    private readonly BulkCardDAL _dal;
    private readonly CardImageRenderer _renderer;
    private readonly BhashWhatsAppService _whatsAppService;
    private readonly SendGridEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<BulkJobProcessor> _logger;

    public BulkJobProcessor(
        BulkCardDAL dal,
        CardImageRenderer renderer,
        BhashWhatsAppService whatsAppService,
        SendGridEmailService emailService,
        IConfiguration configuration,
        ILogger<BulkJobProcessor> logger)
    {
        _dal = dal;
        _renderer = renderer;
        _whatsAppService = whatsAppService;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid jobId, CancellationToken ct)
    {
        // 1. Load job
        var job = await _dal.LoadJobAsync(jobId, ct);

        if (job == null)
            throw new InvalidOperationException("Bulk job not found.");

        // 2. Load pending recipients
        var recipients = await _dal.LoadJobRecipientsAsync(jobId, ct);

        _logger.LogInformation(
            "Starting bulk job {JobId}. Recipients: {Count}",
            jobId,
            recipients.Count);

        foreach (var recipient in recipients)
        {
            ct.ThrowIfCancellationRequested();

            string? generatedImage = null;

            try
            {
                // 3. Mark recipient as Processing
                await _dal.UpdateRecipientAsync(
                    jobId,
                    recipient.RecipientId,
                    "Processing",
                    null,
                    null,
                    ct);

                // 4. Validate output type
                if (job.OutputType is not ("Image" or "PDF"))
                {
                    throw new NotSupportedException(
                        $"Unsupported output type: {job.OutputType}");
                }

                // 5. Generate personalized image
                generatedImage = await _renderer.GenerateAsync(
                    job,
                    recipient,
                    ct);

                if (string.IsNullOrWhiteSpace(generatedImage))
                {
                    throw new InvalidOperationException("Image renderer returned an empty image path.");
                }

                // Generate a real PDF when the selected WhatsApp template
                // requires a document.
                string? generatedPdf = null;

                if (job.TemplateSendType == 4)
                {
                    generatedPdf = await _renderer.GeneratePdfFromImageAsync(
                        generatedImage,
                        ct);
                }

                // 6. Read recipient details
                string recipientName = recipient.FullName ?? "";
                string recipientEmail = recipient.Email ?? "";
                string recipientMobile = recipient.Mobile ?? "";

                string channels = job.Channels ?? "";

                bool sendWhatsApp =
                    channels.Equals(
                        "WhatsApp",
                        StringComparison.OrdinalIgnoreCase) ||
                    channels.Equals(
                        "Both",
                        StringComparison.OrdinalIgnoreCase);

                bool sendEmail =
                    channels.Equals(
                        "Email",
                        StringComparison.OrdinalIgnoreCase) ||
                    channels.Equals(
                        "Both",
                        StringComparison.OrdinalIgnoreCase);

                if (!sendWhatsApp && !sendEmail)
                {
                    throw new NotSupportedException(
                        $"Unsupported delivery channel: {channels}");
                }

                // 7. Build public image URL
                // 7. Build public image URL only when WhatsApp needs media.
                //            string? mediaUrl = null;

                //            bool whatsappNeedsMedia =
                //                sendWhatsApp &&
                //                job.TemplateSendType is 2 or 3 or 4;

                //            if (whatsappNeedsMedia)
                //            {
                //                string publicBaseUrl =
                //_configuration["BhashSMS:BulkMedia:PublicBaseUrl"]?.TrimEnd('/')
                //?? throw new InvalidOperationException(
                //    "BhashSMS:BulkMedia:PublicBaseUrl is missing from configuration.");

                //                if (!Uri.TryCreate(
                //                        publicBaseUrl,
                //                        UriKind.Absolute,
                //                        out var publicUri) ||
                //                    publicUri.Scheme != Uri.UriSchemeHttps)
                //                {
                //                    throw new InvalidOperationException(
                //                        "BulkMedia:PublicBaseUrl must be a valid HTTPS URL.");
                //                }

                //                mediaUrl = publicBaseUrl + "/" +
                //                    generatedImage.TrimStart('/');
                //            }

                // 7. Build public media URL
                string? mediaUrl = null;

                if (sendWhatsApp)
                {
                    switch (job.TemplateSendType)
                    {
                        // 1 = Text only
                        case 1:
                            mediaUrl = null;
                            break;

                        // 2 = Text + Image
                        case 2:
                            {
                                if (string.IsNullOrWhiteSpace(generatedImage))
                                {
                                    throw new InvalidOperationException(
                                        "Generated image URL is missing.");
                                }

                                string publicBaseUrl =
                                    _configuration[
                                        "BhashSMS:BulkMedia:PublicBaseUrl"]?.TrimEnd('/')
                                    ?? throw new InvalidOperationException(
                                        "BhashSMS:BulkMedia:PublicBaseUrl is missing.");

                                if (!Uri.TryCreate(
                                        publicBaseUrl,
                                        UriKind.Absolute,
                                        out var publicUri) ||
                                    publicUri.Scheme != Uri.UriSchemeHttps)
                                {
                                    throw new InvalidOperationException(
                                        "PublicBaseUrl must be a valid HTTPS URL.");
                                }

                                mediaUrl = publicBaseUrl + "/" +
                                    generatedImage.TrimStart('/');

                                break;
                            }

                        // 3 = Text + Common Video
                        case 3:
                            {
                                mediaUrl =
                                    _configuration[
                                        "BhashSMS:BulkMedia:VideoUrl"];

                                if (string.IsNullOrWhiteSpace(mediaUrl))
                                {
                                    throw new InvalidOperationException(
                                        "BhashSMS:BulkMedia:VideoUrl is missing.");
                                }

                                if (!Uri.TryCreate(
                                        mediaUrl,
                                        UriKind.Absolute,
                                        out var videoUri) ||
                                    videoUri.Scheme != Uri.UriSchemeHttps)
                                {
                                    throw new InvalidOperationException(
                                        "VideoUrl must be a valid HTTPS URL.");
                                }

                                break;
                            }

                        // 4 = Text + Personalized PDF
                        case 4:
                            {
                                if (string.IsNullOrWhiteSpace(generatedPdf))
                                {
                                    throw new InvalidOperationException(
                                        "Generated PDF URL is missing.");
                                }

                                string publicBaseUrl =
                                    _configuration[
                                        "BhashSMS:BulkMedia:PublicBaseUrl"]?.TrimEnd('/')
                                    ?? throw new InvalidOperationException(
                                        "BhashSMS:BulkMedia:PublicBaseUrl is missing.");

                                if (!Uri.TryCreate(
                                        publicBaseUrl,
                                        UriKind.Absolute,
                                        out var publicUri) ||
                                    publicUri.Scheme != Uri.UriSchemeHttps)
                                {
                                    throw new InvalidOperationException(
                                        "PublicBaseUrl must be a valid HTTPS URL.");
                                }

                                mediaUrl = publicBaseUrl + "/" +
                                    generatedPdf.TrimStart('/');

                                break;
                            }

                        default:
                            throw new InvalidOperationException(
                                $"Unsupported WhatsApp SendType: {job.TemplateSendType}");
                    }
                }
                //string? mediaUrl = null;

                //if (sendWhatsApp)
                //{
                //    string publicBaseUrl =
                //        _configuration["BhashSMS:BulkMedia:PublicBaseUrl"]?.TrimEnd('/')
                //        ?? throw new InvalidOperationException(
                //            "BhashSMS:BulkMedia:PublicBaseUrl is missing.");

                //    if (!Uri.TryCreate(
                //        publicBaseUrl,
                //        UriKind.Absolute,
                //        out var publicUri) ||
                //        publicUri.Scheme != Uri.UriSchemeHttps)
                //    {
                //        throw new InvalidOperationException(
                //            "BulkMedia:PublicBaseUrl must be a valid HTTPS URL.");
                //    }

                //    switch (job.TemplateSendType)
                //    {
                //        case 1:
                //            // Text only. No media required.
                //            mediaUrl = null;
                //            break;

                //        case 2:
                //            // Text + Image.
                //            mediaUrl = publicBaseUrl + "/" +
                //                generatedImage.TrimStart('/');
                //            break;

                //        case 3:
                //            // Text + Video.
                //            // This must be an actual hosted MP4 URL.
                //            mediaUrl =
                //                _configuration["BhashSMS:BulkMedia:VideoUrl"];

                //            if (string.IsNullOrWhiteSpace(mediaUrl) ||
                //                !Uri.TryCreate(mediaUrl, UriKind.Absolute, out var videoUri) ||
                //                videoUri.Scheme != Uri.UriSchemeHttps)
                //            {
                //                throw new InvalidOperationException(
                //                    "A valid HTTPS MP4 VideoUrl is required.");
                //            }

                //            break;

                //        case 4:
                //            // Text + PDF document.
                //            if (string.IsNullOrWhiteSpace(generatedPdf))
                //            {
                //                throw new InvalidOperationException(
                //                    "Generated PDF URL is missing.");
                //            }

                //            mediaUrl = publicBaseUrl + "/" +
                //                generatedPdf.TrimStart('/');
                //            break;

                //        default:
                //            throw new InvalidOperationException(
                //                $"Unsupported WhatsApp SendType: {job.TemplateSendType}");
                //    }
                //}



                // 8. Prepare WhatsApp template parameters
                var parameterValues = new Dictionary<int, string>
                {
                    [1] = recipient.Text1 ?? recipientName,
                    [2] = recipient.Text2 ?? "",
                    [3] = recipient.Text3 ?? "",
                    [4] = recipient.Text4 ?? ""
                };

                // Apply the job-level parameterValues submitted in the API request.
                // These override recipient Text1-Text4, matching CardImageRenderer.
                if (!string.IsNullOrWhiteSpace(job.ParameterValuesJson))
                {
                    var customValues =
                        System.Text.Json.JsonSerializer
                            .Deserialize<Dictionary<string, string>>(
                                job.ParameterValuesJson);

                    if (customValues != null)
                    {
                        foreach (var item in customValues)
                        {
                            if (int.TryParse(item.Key, out int parameterNumber) &&
                                parameterNumber >= 1 &&
                                parameterNumber <= 4)
                            {
                                parameterValues[parameterNumber] =
                                    item.Value ?? "";
                            }
                        }
                    }
                }

                int parameterCount = Math.Clamp(
                    job.TemplateParameterCount,
                    0,
                    4);

                var parameters = Enumerable.Range(1, parameterCount)
                    .Select(number => parameterValues[number])
                    .ToList();

                parameters = parameters
                    .Take(parameterCount)
                    .ToList();

                // 9. Prepare template details
                string templateName = job.TemplateName ?? "";

                // CORRECT DATABASE MAPPING:
                //
                // TemplateType:
                // 1 = Utility
                // 2 = Marketing
                //
                // SendType:
                // 1 = Text
                // 2 = Text + Image
                // 3 = Text + Video
                // 4 = Text + Document

                // Select API endpoint using TemplateType
                int utilMark = job.TemplateType switch
                {
                    1 => 1, // Utility endpoint
                    2 => 0, // Marketing endpoint
                    _ => throw new InvalidOperationException(
                        $"Invalid TemplateType: {job.TemplateType}")
                };

                // Select message/media type using SendType
                string templateType = job.TemplateSendType switch
                {
                    1 => "text",
                    2 => "textimage",
                    3 => "textvideo",
                    4 => "textdocument",
                    _ => throw new InvalidOperationException(
                        $"Invalid SendType: {job.TemplateSendType}")
                };

                DeliveryResult? whatsappResult = null;
                DeliveryResult? emailResult = null;

                // 10. Send WhatsApp
                if (sendWhatsApp)
                {
                    if (string.IsNullOrWhiteSpace(recipientMobile))
                    {
                        whatsappResult = new DeliveryResult
                        {
                            Success = false,
                            Response = "Recipient mobile number is missing."
                        };
                    }
                    else if (string.IsNullOrWhiteSpace(templateName))
                    {
                        whatsappResult = new DeliveryResult
                        {
                            Success = false,
                            Response = "WhatsApp template name is missing."
                        };
                    }
                    else
                    {
                        // Existing BhashWhatsAppService expects int adminId.
                        // Passing 0 selects the configured Default account.
                        Guid bhashAccountAdminId = job.AdminUserId;

                        _logger.LogInformation(
                            "WhatsApp template {TemplateName}: TemplateType={TemplateType}, SendType={SendType}, EndpointType={EndpointType}, MessageType={MessageType}",
                            templateName,
                            job.TemplateType,
                            job.TemplateSendType,
                            utilMark == 1 ? "Utility" : "Marketing",
                            templateType);

                        whatsappResult =
                            await _whatsAppService.SendWhatsAppAsync(
                                bhashAccountAdminId,
                                recipientName,
                                recipientMobile,
                                templateName,
                                parameters,
                                utilMark,
                                templateType,
                                mediaUrl,
                                ct);
                    }
                }

                // 11. Send Email
                // 11. Send Email
                if (sendEmail)
                {
                    if (string.IsNullOrWhiteSpace(recipientEmail))
                    {
                        emailResult = new DeliveryResult
                        {
                            Success = false,
                            Response = "Recipient email is missing."
                        };
                    }
                    else
                    {
                        string personalizedMessage =
                            BuildMessage(job, recipient, parameterValues);

                        emailResult = await _emailService.SendAsync(
                            recipientName,
                            recipientEmail,
                            personalizedMessage,
                            mediaUrl,
                            generatedImage,
                            ct);
                    }
                }

                // 12. Determine overall delivery status
                bool overallSuccess =
                    (!sendWhatsApp || whatsappResult?.Success == true) &&
                    (!sendEmail || emailResult?.Success == true);

                var errors = new List<string>();

                if (whatsappResult is { Success: false })
                {
                    errors.Add(
                        "WhatsApp: " + whatsappResult.Response);
                }

                if (emailResult is { Success: false })
                {
                    errors.Add(
                        "Email: " + emailResult.Response);
                }

                string deliveryError = string.Join(" | ", errors);

                // 13. Log delivery result
                _logger.LogInformation(
                    "Recipient {RecipientId}, Job {JobId}. WhatsApp={WhatsApp}, Email={Email}",
                    recipient.RecipientId,
                    jobId,
                    whatsappResult?.Success,
                    emailResult?.Success);

                // 14. Update recipient status
                await _dal.UpdateRecipientAsync(
                    jobId,
                    recipient.RecipientId,
                    overallSuccess ? "Success" : "Failed",
                    generatedImage,
                    overallSuccess ? null : deliveryError,
                    ct);
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed processing recipient {RecipientId} for job {JobId}",
                    recipient.RecipientId,
                    jobId);

                await _dal.UpdateRecipientAsync(
                    jobId,
                    recipient.RecipientId,
                    "Failed",
                    generatedImage,
                    ex.Message,
                    ct);
            }

            // 15. Update job counters after each recipient
            await _dal.UpdateJobCountersAsync(jobId, ct);
        }

        // 16. Final counter update
        await _dal.UpdateJobCountersAsync(jobId, ct);

        // 17. Complete job
        await _dal.CompleteJobAsync(jobId, ct);

        _logger.LogInformation(
            "Bulk job {JobId} processing completed.",
            jobId);
    }

    private static string BuildMessage(
    BulkJobDetails job,
    BulkRecipientDetails recipient,
    Dictionary<int, string> parameterValues)
    {
        string message = job.TemplateMessage ?? "Hello {{1}}";

        for (int i = 1; i <= 4; i++)
        {
            message = message.Replace(
                "{{" + i + "}}",
                parameterValues.TryGetValue(i, out var value)
                    ? value
                    : "");
        }

        message = message.Replace(
            "{{Name}}",
            recipient.FullName ?? "");

        return message;
    }
}
