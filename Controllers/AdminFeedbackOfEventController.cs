using CRUDAppUsingADO.DataAccess;
using CRUDAppUsingADO.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CRUDAppUsingADO.Controllers
{
    [ApiController]
    [Route("admin/feedback-of-event")]
    [Authorize(Roles = "Admin")]
    public class AdminFeedbackOfEventController : ControllerBase
    {
        private readonly FeedbackOfEventDAL _feedbackOfEventDAL;
        private readonly AdminEventDAL _eventDAL;
        private readonly AdminProfileDAL _adminProfileDAL;

        public AdminFeedbackOfEventController(
            FeedbackOfEventDAL feedbackOfEventDAL,
            AdminEventDAL eventDAL,
            AdminProfileDAL adminProfileDAL)
        {
            _feedbackOfEventDAL = feedbackOfEventDAL;
            _eventDAL = eventDAL;
            _adminProfileDAL = adminProfileDAL;
        }

        private bool TryGetAdminId(out Guid adminId)
        {
            adminId = Guid.Empty;

            string? userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub");

            return Guid.TryParse(userId, out adminId)
                   && adminId != Guid.Empty;
        }

        private async Task<bool> IsEnabledAdminAsync(Guid adminId)
        {
            return await _adminProfileDAL.IsAdminEnabledAsync(adminId);
        }

        private async Task<bool> IsAdminEventOwnerAsync(
            int eventId,
            Guid adminId)
        {
            var eventDetails =
                await _eventDAL.GetByIdAsync(eventId, adminId);

            return eventDetails != null;
        }

        // GET: /admin/feedback-of-event
        // GET: /admin/feedback-of-event?eventId=5
        [HttpGet]
        public async Task<IActionResult> GetAllFeedbackOfEvent(
            [FromQuery] int? eventId,
            CancellationToken cancellationToken)
        {
            if (!TryGetAdminId(out Guid adminId))
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Invalid admin token."
                });
            }

            if (!await IsEnabledAdminAsync(adminId))
            {
                return Forbid();
            }

            if (eventId.HasValue)
            {
                if (eventId.Value <= 0)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid Event ID."
                    });
                }

                if (!await IsAdminEventOwnerAsync(eventId.Value, adminId))
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Event not found or you do not have access."
                    });
                }
            }

            var feedback =
                await _feedbackOfEventDAL.GetAllAdminFeedbackOfEventAsync(
                    adminId, eventId, cancellationToken);

            return Ok(new
            {
                success = true,
                totalRecords = feedback.Count,
                feedback
            });
        }

        // GET: /admin/feedback-of-event/5
        [HttpGet("{eventId:int}")]
        public async Task<IActionResult> GetFeedbackOfEventByEventId(
            int eventId,
            CancellationToken cancellationToken)
        {
            if (eventId <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid Event ID."
                });
            }

            if (!TryGetAdminId(out Guid adminId))
                return Unauthorized(new { message = "Invalid admin token." });

            if (!await IsEnabledAdminAsync(adminId))
                return Forbid();

            if (!await IsAdminEventOwnerAsync(eventId, adminId))
            {
                return NotFound(new
                {
                    success = false,
                    message = "Event not found or you do not have access."
                });
            }

            var feedback =
                await _feedbackOfEventDAL.GetAdminFeedbackOfEventAsync(
                    eventId, adminId, cancellationToken);

            return Ok(new
            {
                success = true,
                eventId,
                totalRecords = feedback.Count,
                feedback
            });
        }

        // PATCH: /admin/feedback-of-event/5/10/approval

        // POST: api/admin/{eventId}/{feedbackId}/approval
        [HttpPost("{eventId:int}/{feedbackId:int}/approval")]
        public async Task<IActionResult> UpdateFeedbackOfEventApproval(
            int eventId,
            int feedbackId,
            [FromBody] FeedbackOfEventApprovalDto dto,
            CancellationToken cancellationToken)
        {
            if (eventId <= 0 || feedbackId <= 0 || dto == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request details."
                });
            }

            if (!TryGetAdminId(out Guid adminId))
                return Unauthorized(new
                {
                    message = "Invalid admin token."
                });

            if (!await IsEnabledAdminAsync(adminId))
                return Forbid();

            if (!await IsAdminEventOwnerAsync(eventId, adminId))
            {
                return NotFound(new
                {
                    success = false,
                    message = "Event not found or you do not have access."
                });
            }

            bool updated =
                await _feedbackOfEventDAL.UpdateFeedbackOfEventApprovalAsync(
                    eventId,
                    feedbackId,
                    adminId,
                    dto.IsApproved,
                    cancellationToken);

            if (!updated)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Feedback not found for this event."
                });
            }

            return Ok(new
            {
                success = true,
                eventId,
                feedbackId,
                isApproved = dto.IsApproved,
                message = dto.IsApproved
                    ? "Event feedback approved successfully."
                    : "Event feedback disabled successfully."
            });
        }

    }
}