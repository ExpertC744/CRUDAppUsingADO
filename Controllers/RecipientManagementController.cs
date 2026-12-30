using ClosedXML.Excel;
using CRUDAppUsingADO.DataAccess;
using CRUDAppUsingADO.Models.Bulk;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using CRUDAppUsingADO.Models;

namespace CRUDAppUsingADO.Controllers;

[ApiController]
[Route("admin/recipients")]
[Authorize(Roles = "Admin")]
public sealed class RecipientManagementController(
    RecipientManagementDAL dal, AdminProfileDAL adminProfileDAL, AdminEventDAL eventDAL, EventRegistrationDAL registrationDAL) : ControllerBase
{
    private bool TryGetAdminId(out Guid id)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
        return Guid.TryParse(claim?.Value, out id);
    }

    private async Task<bool> IsEnabledAdminAsync(Guid id, CancellationToken ct)
        => await adminProfileDAL.IsAdminEnabledAsync(id);

    [HttpPost]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] RecipientCreateDto dto, CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId)) return Unauthorized();
        if (!await IsEnabledAdminAsync(adminId, ct)) return Forbid();
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (string.IsNullOrWhiteSpace(dto.Email) && string.IsNullOrWhiteSpace(dto.Mobile))
            return BadRequest("At least one contact field (Email or Mobile) is required.");
        if (!ValidMobile(dto.Mobile)) return BadRequest("Mobile must contain 10 to 15 digits.");
        var result = await dal.AddAsync(adminId, dto, ct);
        if (result.Id == 0) return Conflict(new { message = result.Conflict });
        return CreatedAtAction(nameof(GetAll), new { recipientId = result.Id }, new { recipientId = result.Id, message = "Recipient added successfully." });
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] RecipientUpdateDto dto, CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId)) return Unauthorized();
        if (!await IsEnabledAdminAsync(adminId, ct)) return Forbid();
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (string.IsNullOrWhiteSpace(dto.Email) && string.IsNullOrWhiteSpace(dto.Mobile))
            return BadRequest("At least one contact field (Email or Mobile) is required.");
        if (!ValidMobile(dto.Mobile)) return BadRequest("Mobile must contain 10 to 15 digits.");
        var result = await dal.UpdateAsync(adminId, id, dto, ct);
        if (result.Conflict != null) return Conflict(new { message = result.Conflict });
        return result.Updated ? Ok(new { message = "Recipient updated successfully." }) : NotFound();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId)) return Unauthorized();
        if (!await IsEnabledAdminAsync(adminId, ct)) return Forbid();
        var deleted = await dal.SoftDeleteAsync(adminId, id, ct);
        return deleted ? Ok(new { message = "Recipient deleted successfully." }) : Conflict(new { message = "Recipient was not found or is currently used by a pending/processing job." });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? groupName,
        [FromQuery] string? duplicateType,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!TryGetAdminId(out var adminId)) return Unauthorized();
        if (!await IsEnabledAdminAsync(adminId, ct)) return Forbid();
        if (duplicateType != null && !new[] { "Name", "Email", "Mobile" }.Contains(duplicateType, StringComparer.OrdinalIgnoreCase))
            return BadRequest("duplicateType must be Name, Email or Mobile.");
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var result = await dal.GetAsync(adminId, search, groupName,
            duplicateType == null ? null : char.ToUpperInvariant(duplicateType[0]) + duplicateType[1..].ToLowerInvariant(),
            isActive, page, pageSize, ct);
        return Ok(result);
    }


    // POST: api/admin/{id}/status
    [HttpPost("{id:long}/status")]
    public async Task<IActionResult> SetStatus(
        long id,
        [FromBody] RecipientStatusDto dto,
        CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId))
            return Unauthorized();

        if (!await IsEnabledAdminAsync(adminId, ct))
            return Forbid();

        if (id <= 0 || dto == null)
            return BadRequest(new
            {
                success = false,
                message = "Invalid request."
            });

        var updated = await dal.SetStatusAsync(
            adminId,
            id,
            dto.IsActive,
            ct);

        return updated
            ? Ok(new
            {
                success = true,
                message = dto.IsActive
                    ? "Recipient activated."
                    : "Recipient deactivated."
            })
            : NotFound(new
            {
                success = false,
                message = "Recipient not found."
            });
    }


    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId)) return Unauthorized();
        if (!await IsEnabledAdminAsync(adminId, ct)) return Forbid();
        if (file == null || file.Length == 0) return BadRequest("Please select an Excel file.");
        if (file.Length > 20_000_000) return BadRequest("Maximum Excel file size is 20 MB.");
        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Only .xlsx files are supported.");

        var rows = new List<RecipientRow>();
        var errors = new List<string>();
        try
        {
            await using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet == null) return BadRequest("Excel worksheet not found.");
            var headerRow = sheet.Row(1);
            var headers = headerRow.CellsUsed().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
            if (!headers.ContainsKey("Name")) return BadRequest("Required Excel column 'Name' is missing.");
            string? Value(IXLRow row, string key) => headers.TryGetValue(key, out var col) ? row.Cell(col).GetString().Trim() : null;
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            for (var rowNo = 2; rowNo <= lastRow; rowNo++)
            {
                var row = sheet.Row(rowNo);
                if (!row.CellsUsed().Any()) continue;
                var name = Value(row, "Name") ?? "";
                var email = Value(row, "Email");
                var mobile = Value(row, "Mobile");
                if (string.IsNullOrWhiteSpace(name) || (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(mobile)))
                { errors.Add($"Row {rowNo}: Name and at least one of Email or Mobile are required."); continue; }
                if (!string.IsNullOrWhiteSpace(email) && !new EmailAddressAttribute().IsValid(email))
                { errors.Add($"Row {rowNo}: Invalid email address."); continue; }
                if (!ValidMobile(mobile))
                { errors.Add($"Row {rowNo}: Mobile must contain 10 to 15 digits when supplied."); continue; }
                rows.Add(new RecipientRow
                {
                    FullName = name.Trim(), Email = email, Mobile = mobile,
                    GroupName = Value(row, "GroupName"), Text1 = Value(row, "Text1"), Text2 = Value(row, "Text2"),
                    Text3 = Value(row, "Text3"), Text4 = Value(row, "Text4")
                });
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return BadRequest(new { message = "The uploaded file is not a valid Excel workbook.", detail = ex.Message });
        }

        var imported = await dal.ImportAsync(adminId, rows, Path.GetFileName(file.FileName), ct);
        return Ok(new RecipientImportResult
        {
            Inserted = imported.inserted,
            Duplicates = imported.duplicates,
            Invalid = errors.Count,
            Errors = errors
        });
    }

    [HttpGet("sample-excel")]
    public IActionResult DownloadSampleExcel()
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Recipients");
        var headers = new[] { "Name", "Email", "Mobile", "GroupName", "Text1", "Text2", "Text3", "Text4" };
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
        ws.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        ws.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.LightBlue;
        ws.Cell(2, 1).Value = "Rahul Sharma";
        ws.Cell(2, 2).Value = "rahul@example.com";
        ws.Cell(2, 3).Value = "9876543210";
        ws.Cell(2, 4).Value = "Diwali 2026";
        ws.Cell(2, 5).Value = "Dear";
        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "CustomPlus_Recipients_Sample.xlsx");
    }

    private static bool ValidMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return true;
        if (mobile.Any(c => !char.IsDigit(c) && !"+() .-".Contains(c))) return false;
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        return digits.Length is >= 10 and <= 15;
    }


    // 1. GET ALL ACTIVE RECIPIENTS
    [HttpGet("active")]
    public async Task<IActionResult> GetActiveRecipients(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!TryGetAdminId(out var adminId))
            return Unauthorized();

        if (!await IsEnabledAdminAsync(adminId, ct))
            return Forbid();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var result = await dal.GetAsync(
            adminId, search, null, null, true,
            page, pageSize, ct);

        return Ok(new
        {
            success = true,
            status = "Active",
            totalRecords = result.TotalRecords,
            page = result.Page,
            pageSize = result.PageSize,
            totalPages = result.TotalPages,
            data = result.Recipients
        });
    }


    // 2. GET ALL INACTIVE RECIPIENTS
    [HttpGet("inactive")]
    public async Task<IActionResult> GetInactiveRecipients(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!TryGetAdminId(out var adminId))
            return Unauthorized();

        if (!await IsEnabledAdminAsync(adminId, ct))
            return Forbid();

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var result = await dal.GetAsync(
            adminId, search, null, null, false,
            page, pageSize, ct);

        return Ok(new
        {
            success = true,
            status = "Inactive",
            totalRecords = result.TotalRecords,
            page = result.Page,
            pageSize = result.PageSize,
            totalPages = result.TotalPages,
            data = result.Recipients
        });
    }


    // 3. ENABLE MULTIPLE RECIPIENTS

    // 3. ENABLE MULTIPLE RECIPIENTS
    // POST: api/admin/bulk/enable

    [HttpPost("bulk/enable")]
    public async Task<IActionResult> EnableMultipleRecipients(
        [FromBody] RecipientBulkActionDto dto,
        CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId))
            return Unauthorized();

        if (!await IsEnabledAdminAsync(adminId, ct))
            return Forbid();

        if (dto == null ||
            dto.RecipientIds == null ||
            dto.RecipientIds.Count == 0)
        {
            return BadRequest(new
            {
                success = false,
                message = "Please select at least one recipient."
            });
        }

        if (dto.RecipientIds.Count > 500 ||
            dto.RecipientIds.Any(id => id <= 0))
        {
            return BadRequest(new
            {
                success = false,
                message = "Select between 1 and 500 valid recipient IDs."
            });
        }

        var updated = await dal.SetStatusBulkAsync(
            adminId,
            dto.RecipientIds,
            true,
            ct);

        return Ok(new
        {
            success = true,
            message = "Selected recipients enabled successfully.",
            requested = dto.RecipientIds.Distinct().Count(),
            enabled = updated
        });
    }



    // 4. DISABLE MULTIPLE RECIPIENTS

    // POST: api/admin/bulk/disable

    [HttpPost("bulk/disable")]
    public async Task<IActionResult> DisableMultipleRecipients(
        [FromBody] RecipientBulkActionDto dto,
        CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId))
            return Unauthorized();

        if (!await IsEnabledAdminAsync(adminId, ct))
            return Forbid();

        if (dto == null ||
            dto.RecipientIds == null ||
            dto.RecipientIds.Count == 0)
        {
            return BadRequest(new
            {
                success = false,
                message = "Please select at least one recipient."
            });
        }

        if (dto.RecipientIds.Count > 500 ||
            dto.RecipientIds.Any(id => id <= 0))
        {
            return BadRequest(new
            {
                success = false,
                message = "Select between 1 and 500 valid recipient IDs."
            });
        }

        var updated = await dal.SetStatusBulkAsync(
            adminId,
            dto.RecipientIds,
            false,
            ct);

        return Ok(new
        {
            success = true,
            message = "Selected recipients disabled successfully.",
            requested = dto.RecipientIds.Distinct().Count(),
            disabled = updated
        });
    }



    // 5. REMOVE MULTIPLE RECIPIENTS
    [HttpPost("bulk/remove")]
    public async Task<IActionResult> RemoveMultipleRecipients(
        [FromBody] RecipientBulkActionDto dto,
        CancellationToken ct)
    {
        if (!TryGetAdminId(out var adminId))
            return Unauthorized();

        if (!await IsEnabledAdminAsync(adminId, ct))
            return Forbid();

        if (dto.RecipientIds == null ||
            dto.RecipientIds.Count == 0)
        {
            return BadRequest(new
            {
                success = false,
                message = "Please select at least one recipient."
            });
        }

        if (dto.RecipientIds.Count > 500 ||
            dto.RecipientIds.Any(id => id <= 0))
        {
            return BadRequest(new
            {
                success = false,
                message = "Select between 1 and 500 valid recipient IDs."
            });
        }

        var result = await dal.SoftDeleteBulkAsync(
            adminId, dto.RecipientIds, ct);

        return Ok(new
        {
            success = true,
            message = "Bulk recipient removal completed.",
            requested = dto.RecipientIds.Distinct().Count(),
            deleted = result.Deleted,
            notFound = result.NotFound,
            inUse = result.InUse,
            warning = result.InUse > 0
                ? "Some recipients are currently used in Pending or Processing jobs and could not be removed."
                : null
        });
    }

    // IMPORT EVENT REGISTRATION PARTICIPANTS INTO RECIPIENTS
    // POST: admin/recipients/import-event-registrations/40382

    [HttpPost("import-event-registrations/{eventId:int}")]
    public async Task<IActionResult> ImportEventRegistrations(int eventId, CancellationToken ct)
    {
        // 1. Validate logged-in admin.
        if (!TryGetAdminId(out var adminId))
            return Unauthorized(new
            {
                success = false,
                message = "Invalid admin token."
            });

        // 2. Check admin status.
        if (!await IsEnabledAdminAsync(adminId, ct))
            return Forbid();

        // 3. Validate Event ID.
        if (eventId <= 0)
            return BadRequest(new
            {
                success = false,
                message = "Invalid Event ID."
            });

        // 4. Verify event belongs to this admin.
        var eventDetails = await eventDAL.GetByIdAsync(eventId, adminId);

        if (eventDetails == null)
            return NotFound(new
            {
                success = false,
                message = "Event not found or you do not own this event."
            });

        // 5. Get event registration participants.
        var eventRecipients =
            await registrationDAL.GetEventRecipientsForImportAsync(eventId, ct);

        var rows = eventRecipients.Rows;

        if (rows.Count == 0)
        {
            return Ok(new
            {
                success = true,
                eventId,
                eventName = eventDetails.EventTitle,
                sourceRecords = 0,
                inserted = 0,
                duplicates = 0,
                skipped = eventRecipients.Skipped,
                message = "No valid event participants were found to import."
            });
        }

        // 6. Import into CardRecipients for this admin.
        // Existing ImportAsync handles duplicate checking and mobile normalization.
        var imported = await dal.ImportAsync(
            adminId,
            rows,
            $"Event Registration - {eventId}",
            ct);

        // 7. Return import summary.
        return Ok(new
        {
            success = true,
            message = "Event registration participants imported into recipients successfully.",

            eventId,
            eventName = eventDetails.EventTitle,

            sourceRecords = rows.Count + eventRecipients.Skipped,

            inserted = imported.inserted,
            duplicates = imported.duplicates,
            skipped = eventRecipients.Skipped,

            totalProcessed = rows.Count + eventRecipients.Skipped
        });
    }

}
