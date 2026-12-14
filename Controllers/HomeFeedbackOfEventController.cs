using CRUDAppUsingADO.DataAccess;
using CRUDAppUsingADO.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CRUDAppUsingADO.Controllers
{
    [ApiController]
    [Route("home/feedback-of-event")]
    public class HomeFeedbackOfEventController : ControllerBase
    {
        private readonly FeedbackOfEventDAL _feedbackOfEventDAL;
        private readonly AdminEventDAL _eventDAL;

        public HomeFeedbackOfEventController(
            FeedbackOfEventDAL feedbackOfEventDAL,
            AdminEventDAL eventDAL)
        {
            _feedbackOfEventDAL = feedbackOfEventDAL;
            _eventDAL = eventDAL;
        }

        // POST: /home/feedback-of-event/{eventId}
        [AllowAnonymous]
        [HttpPost("{eventId:int}")]
        public async Task<IActionResult> SubmitFeedbackOfEvent(
            int eventId,
            [FromBody] FeedbackOfEventSubmitDto dto,
            CancellationToken cancellationToken)
        {
            if (eventId <= 0 || dto == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid event or feedback details."
                });
            }

            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            if (dto.EventId != eventId)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Event ID in URL and request body must match."
                });
            }

            bool eventAvailable = await _feedbackOfEventDAL.IsPublicEventAvailableForFeedbackAsync(eventId, cancellationToken);

            if (!eventAvailable)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Event not found, disabled, or not approved."
                });
            }

            int feedbackId =
                await _feedbackOfEventDAL.SubmitFeedbackOfEventAsync(
                    dto, cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Feedback submitted successfully. It is waiting for admin approval.",
                feedbackId,
                eventId,
                isApproved = false
            });
        }

        // GET: /home/feedback-of-event/{eventId}
        [AllowAnonymous]
        [HttpGet("{eventId:int}")]
        public async Task<IActionResult> GetApprovedFeedbackOfEvent(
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

            bool eventAvailable =
    await _feedbackOfEventDAL.IsPublicEventAvailableForFeedbackAsync(
        eventId, cancellationToken);

            if (!eventAvailable)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Event not found, disabled, or not approved."
                });
            }

            var feedback =
                await _feedbackOfEventDAL.GetApprovedFeedbackOfEventAsync(
                    eventId, cancellationToken);

            return Ok(new
            {
                success = true,
                eventId,
                totalRecords = feedback.Count,
                feedback
            });
        }
    }
}