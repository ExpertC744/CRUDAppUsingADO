using CRUDAppUsingADO.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace CRUDAppUsingADO.DataAccess
{
    public class FeedbackOfEventDAL
    {
        private readonly string _connectionString;

        public FeedbackOfEventDAL(IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "DefaultConnection is missing.");
        }

        // 1. Public user submits event feedback.
        // New feedback is always pending approval.
        public async Task<int> SubmitFeedbackOfEventAsync(
            FeedbackOfEventSubmitDto dto,
            CancellationToken cancellationToken = default)
        {
            const string query = @"
                INSERT INTO EventFeedback
                (
                    EventId,
                    FullName,
                    Email,
                    Mobile,
                    Feedback,
                    IsApproved,
                    CreatedAt
                )
                OUTPUT INSERTED.FeedbackId
                VALUES
                (
                    @EventId,
                    @FullName,
                    @Email,
                    @Mobile,
                    @Feedback,
                    0,
                    SYSUTCDATETIME()
                );";

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@EventId", SqlDbType.Int)
                .Value = dto.EventId;

            command.Parameters.Add("@FullName", SqlDbType.NVarChar, 300)
                .Value = dto.FullName.Trim();

            command.Parameters.Add("@Email", SqlDbType.NVarChar, 300)
                .Value = dto.Email.Trim();

            command.Parameters.Add("@Mobile", SqlDbType.NVarChar, 40)
                .Value = dto.Mobile.Trim();

            command.Parameters.Add("@Feedback", SqlDbType.NVarChar, 2000)
                .Value = dto.Feedback.Trim();

            await connection.OpenAsync(cancellationToken);

            object? result = await command.ExecuteScalarAsync(cancellationToken);

            return Convert.ToInt32(result);
        }

        // 2. Public API: only approved feedback.
        // Email and mobile are not exposed publicly.
        public async Task<List<FeedbackOfEventDto>>
            GetApprovedFeedbackOfEventAsync(
                int eventId,
                CancellationToken cancellationToken = default)
        {
            const string query = @"
                SELECT
                    FeedbackId,
                    EventId,
                    FullName,
                    Feedback,
                    IsApproved,
                    CreatedAt,
                    UpdatedAt
                FROM EventFeedback
                WHERE EventId = @EventId
                  AND IsApproved = 1
                ORDER BY CreatedAt DESC;";

            var list = new List<FeedbackOfEventDto>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

            await connection.OpenAsync(cancellationToken);

            using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(new FeedbackOfEventDto
                {
                    FeedbackId = reader.GetInt32(reader.GetOrdinal("FeedbackId")),
                    EventId = reader.GetInt32(reader.GetOrdinal("EventId")),
                    FullName = reader.GetString(reader.GetOrdinal("FullName")),
                    Feedback = reader.GetString(reader.GetOrdinal("Feedback")),
                    IsApproved = reader.GetBoolean(reader.GetOrdinal("IsApproved")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                    UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt"))
                        ? null
                        : reader.GetDateTime(reader.GetOrdinal("UpdatedAt"))
                });
            }

            return list;
        }

        // 3. Admin API: get feedback for one owned event.
        public async Task<List<FeedbackOfEventDto>>
            GetAdminFeedbackOfEventAsync(
                int eventId,
                Guid adminId,
                CancellationToken cancellationToken = default)
        {
            const string query = @"
                SELECT
                    F.FeedbackId,
                    F.EventId,
                    F.FullName,
                    F.Email,
                    F.Mobile,
                    F.Feedback,
                    F.IsApproved,
                    F.CreatedAt,
                    F.UpdatedAt,
                    E.EventTitle
                FROM EventFeedback F
                INNER JOIN AdminEvents E
                    ON E.EventId = F.EventId
                WHERE F.EventId = @EventId
                  AND E.AdminUserId = @AdminUserId
                ORDER BY F.CreatedAt DESC;";

            var list = new List<FeedbackOfEventDto>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;
            command.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier)
                .Value = adminId;

            await connection.OpenAsync(cancellationToken);

            using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(MapFeedbackOfEvent(reader));
            }

            return list;
        }

        // 4. Admin API: get all feedback for this admin's events.
        // Optional eventId filters the result to one event.
        public async Task<List<FeedbackOfEventDto>>
            GetAllAdminFeedbackOfEventAsync(
                Guid adminId,
                int? eventId = null,
                CancellationToken cancellationToken = default)
        {
            const string query = @"
                SELECT
                    F.FeedbackId,
                    F.EventId,
                    F.FullName,
                    F.Email,
                    F.Mobile,
                    F.Feedback,
                    F.IsApproved,
                    F.CreatedAt,
                    F.UpdatedAt,
                    E.EventTitle
                FROM EventFeedback F
                INNER JOIN AdminEvents E
                    ON E.EventId = F.EventId
                WHERE E.AdminUserId = @AdminUserId
                  AND (@EventId IS NULL OR F.EventId = @EventId)
                ORDER BY F.CreatedAt DESC;";

            var list = new List<FeedbackOfEventDto>();

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier)
                .Value = adminId;

            command.Parameters.Add("@EventId", SqlDbType.Int)
                .Value = (object?)eventId ?? DBNull.Value;

            await connection.OpenAsync(cancellationToken);

            using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                list.Add(MapFeedbackOfEvent(reader));
            }

            return list;
        }

        // 5. Admin API: approve or disable feedback.
        // Ownership is checked in the UPDATE itself.
        public async Task<bool> UpdateFeedbackOfEventApprovalAsync(
            int eventId,
            int feedbackId,
            Guid adminId,
            bool isApproved,
            CancellationToken cancellationToken = default)
        {
            const string query = @"
                UPDATE F
                SET
                    F.IsApproved = @IsApproved,
                    F.UpdatedAt = SYSUTCDATETIME()
                FROM EventFeedback F
                INNER JOIN AdminEvents E
                    ON E.EventId = F.EventId
                WHERE F.FeedbackId = @FeedbackId
                  AND F.EventId = @EventId
                  AND E.AdminUserId = @AdminUserId;";

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@IsApproved", SqlDbType.Bit)
                .Value = isApproved;

            command.Parameters.Add("@FeedbackId", SqlDbType.Int)
                .Value = feedbackId;

            command.Parameters.Add("@EventId", SqlDbType.Int)
                .Value = eventId;

            command.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier)
                .Value = adminId;

            await connection.OpenAsync(cancellationToken);

            int rows = await command.ExecuteNonQueryAsync(cancellationToken);

            return rows > 0;
        }

        public async Task<bool> IsPublicEventAvailableForFeedbackAsync(
    int eventId,
    CancellationToken cancellationToken = default)
        {
            const string query = @"
        SELECT COUNT(1)
        FROM AdminEvents
        WHERE EventId = @EventId
          AND nBit = 1
          AND nSABit = 1;";

            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(query, connection);

            command.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

            await connection.OpenAsync(cancellationToken);

            int count = Convert.ToInt32(
                await command.ExecuteScalarAsync(cancellationToken));

            return count > 0;
        }

        // Private mapper used only by admin queries.
        private static FeedbackOfEventDto MapFeedbackOfEvent(
            SqlDataReader reader)
        {
            int updatedAtOrdinal = reader.GetOrdinal("UpdatedAt");

            return new FeedbackOfEventDto
            {
                FeedbackId = reader.GetInt32(reader.GetOrdinal("FeedbackId")),
                EventId = reader.GetInt32(reader.GetOrdinal("EventId")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                Mobile = reader.GetString(reader.GetOrdinal("Mobile")),
                Feedback = reader.GetString(reader.GetOrdinal("Feedback")),
                IsApproved = reader.GetBoolean(reader.GetOrdinal("IsApproved")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                UpdatedAt = reader.IsDBNull(updatedAtOrdinal)
                    ? null
                    : reader.GetDateTime(updatedAtOrdinal),
                EventTitle = reader.GetString(reader.GetOrdinal("EventTitle"))
            };
        }
    }
}