
using Microsoft.Data.SqlClient;
using System.Data;
using CRUDAppUsingADO.Models;

namespace CRUDAppUsingADO.DataAccess;

public sealed class EventSurveyDAL(IConfiguration config)
{
    private readonly string cs =
        config.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "DefaultConnection missing.");

    // =============================================
    // 1. PUBLIC: GET ENABLED EVENTS
    // =============================================

    public async Task<List<object>> GetPublicEventsAsync(
        CancellationToken ct)
    {
        var events = new List<object>();

        await using var cn = new SqlConnection(cs);
        await cn.OpenAsync(ct);

        const string sql = @"
            SELECT
                EventId,
                EventTitle,
                OrganizationName,
                EventStartDate,
                EventCompletionDate,
                EventTime,
                Venue,
                City,
                State,
                Country,
                Image1,
                BannerImage
            FROM dbo.AdminEvents
            WHERE nBit = 1
            ORDER BY EventId DESC;";

        await using var cmd = new SqlCommand(sql, cn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);

        while (await reader.ReadAsync(ct))
        {
            events.Add(new
            {
                EventId = reader.GetInt32(0),
                EventTitle = reader.GetString(1),
                OrganizationName = reader.GetString(2),
                EventStartDate = reader.GetDateTime(3),
                EventCompletionDate = reader.GetDateTime(4),
                EventTime = reader.GetString(5),
                Venue = reader.GetString(6),
                City = reader.GetString(7),
                State = reader.GetString(8),
                Country = reader.GetString(9),
                Image1 = reader.GetString(10),
                BannerImage = reader.IsDBNull(11)
                    ? null : reader.GetString(11)
            });
        }

        return events;
    }

    // =============================================
    // 2. PUBLIC: GET EVENT DETAILS
    // =============================================

    public async Task<object?> GetPublicEventByIdAsync(
        int eventId,
        CancellationToken ct)
    {
        await using var cn = new SqlConnection(cs);
        await cn.OpenAsync(ct);

        const string sql = @"
            SELECT
                EventId,
                EventTitle,
                OrganizationName,
                EventStartDate,
                EventCompletionDate,
                EventTime,
                Venue,
                City,
                State,
                Country,
                AboutEvent,
                Instructions,
                Image1,
                Image2,
                BannerImage
            FROM dbo.AdminEvents
            WHERE EventId = @EventId
              AND nBit = 1;";

        await using var cmd = new SqlCommand(sql, cn);

        cmd.Parameters.Add("@EventId", SqlDbType.Int)
            .Value = eventId;

        await using var reader = await cmd.ExecuteReaderAsync(ct);

        if (!await reader.ReadAsync(ct))
            return null;

        return new
        {
            EventId = reader.GetInt32(0),
            EventTitle = reader.GetString(1),
            OrganizationName = reader.GetString(2),
            EventStartDate = reader.GetDateTime(3),
            EventCompletionDate = reader.GetDateTime(4),
            EventTime = reader.GetString(5),
            Venue = reader.GetString(6),
            City = reader.GetString(7),
            State = reader.GetString(8),
            Country = reader.GetString(9),
            AboutEvent = reader.GetString(10),
            Instructions = reader.GetString(11),
            Image1 = reader.GetString(12),
            Image2 = reader.IsDBNull(13)
                ? null : reader.GetString(13),
            BannerImage = reader.IsDBNull(14)
                ? null : reader.GetString(14)
        };
    }

    // =============================================
    // 3. PUBLIC: SUBMIT SURVEY
    // =============================================

    public async Task<long> SubmitFeedbackAsync(
        EventSurveyFeedbackDto dto,
        CancellationToken ct)
    {
        await using var cn = new SqlConnection(cs);
        await cn.OpenAsync(ct);

        await using var tx =
            (SqlTransaction)await cn.BeginTransactionAsync(ct);

        try
        {
            // Get AdminUserId directly from AdminEvents.
            const string eventSql = @"
                SELECT AdminUserId
                FROM dbo.AdminEvents
                WHERE EventId = @EventId
                  AND nBit = 1;";

            Guid adminUserId;

            await using (var eventCmd =
                new SqlCommand(eventSql, cn, tx))
            {
                eventCmd.Parameters.Add(
                    "@EventId", SqlDbType.Int).Value = dto.EventId;

                var result = await eventCmd.ExecuteScalarAsync(ct);

                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException(
                        "Event not found or event is disabled.");

                adminUserId = (Guid)result;
            }

            const string insertSql = @"
                INSERT INTO dbo.EventSurveyFeedback
                (
                    EventId,
                    AdminUserId,
                    FullName,
                    Email,
                    Mobile,
                    Q1OverallRating,
                    Q2ContentRating,
                    Q3HearAboutEvent,
                    Q4EventDuration,
                    Q5FutureEvents,
                    CreatedAt
                )
                OUTPUT INSERTED.SurveyId
                VALUES
                (
                    @EventId,
                    @AdminUserId,
                    @FullName,
                    @Email,
                    @Mobile,
                    @Q1,
                    @Q2,
                    @Q3,
                    @Q4,
                    @Q5,
                    SYSUTCDATETIME()
                );";

            await using var cmd =
                new SqlCommand(insertSql, cn, tx);

            cmd.Parameters.Add("@EventId", SqlDbType.Int)
                .Value = dto.EventId;

            cmd.Parameters.Add("@AdminUserId",
                SqlDbType.UniqueIdentifier)
                .Value = adminUserId;

            cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 200)
                .Value = dto.FullName.Trim();

            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 320)
                .Value = dto.Email.Trim();

            cmd.Parameters.Add("@Mobile", SqlDbType.NVarChar, 20)
                .Value = dto.Mobile.Trim();

            cmd.Parameters.Add("@Q1", SqlDbType.Int)
                .Value = dto.Q1OverallRating;

            cmd.Parameters.Add("@Q2", SqlDbType.Int)
                .Value = dto.Q2ContentRating;

            cmd.Parameters.Add("@Q3", SqlDbType.NVarChar, 100)
                .Value = dto.Q3HearAboutEvent;

            cmd.Parameters.Add("@Q4", SqlDbType.NVarChar, 50)
                .Value = dto.Q4EventDuration;

            cmd.Parameters.Add("@Q5", SqlDbType.NVarChar, 50)
                .Value = dto.Q5FutureEvents;

            long surveyId = Convert.ToInt64(
                await cmd.ExecuteScalarAsync(ct));

            await tx.CommitAsync(ct);

            return surveyId;
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    // =============================================
    // 4. ADMIN: GET FEEDBACK
    // =============================================

    public async Task<(int TotalRecords, List<object> Data)>
        GetAdminFeedbackAsync(
            Guid adminUserId,
            int? eventId,
            int page,
            int pageSize,
            CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var data = new List<object>();

        await using var cn = new SqlConnection(cs);
        await cn.OpenAsync(ct);

        const string countSql = @"
            SELECT COUNT(*)
            FROM dbo.EventSurveyFeedback
            WHERE AdminUserId = @AdminUserId
              AND (@EventId IS NULL OR EventId = @EventId);";

        int totalRecords;

        await using (var countCmd =
            new SqlCommand(countSql, cn))
        {
            countCmd.Parameters.Add(
                "@AdminUserId", SqlDbType.UniqueIdentifier)
                .Value = adminUserId;

            countCmd.Parameters.Add("@EventId", SqlDbType.Int)
                .Value = (object?)eventId ?? DBNull.Value;

            totalRecords = Convert.ToInt32(
                await countCmd.ExecuteScalarAsync(ct));
        }

        const string sql = @"
            SELECT
                f.SurveyId,
                f.EventId,
                e.EventTitle,
                f.FullName,
                f.Email,
                f.Mobile,
                f.Q1OverallRating,
                f.Q2ContentRating,
                f.Q3HearAboutEvent,
                f.Q4EventDuration,
                f.Q5FutureEvents,
                f.CreatedAt
            FROM dbo.EventSurveyFeedback f
            INNER JOIN dbo.AdminEvents e
                ON e.EventId = f.EventId
            WHERE f.AdminUserId = @AdminUserId
              AND (@EventId IS NULL OR f.EventId = @EventId)
            ORDER BY f.SurveyId DESC
            OFFSET @Offset ROWS
            FETCH NEXT @PageSize ROWS ONLY;";

        await using var cmd = new SqlCommand(sql, cn);

        cmd.Parameters.Add("@AdminUserId",
            SqlDbType.UniqueIdentifier).Value = adminUserId;

        cmd.Parameters.Add("@EventId", SqlDbType.Int)
            .Value = (object?)eventId ?? DBNull.Value;

        cmd.Parameters.Add("@Offset", SqlDbType.Int)
            .Value = (page - 1) * pageSize;

        cmd.Parameters.Add("@PageSize", SqlDbType.Int)
            .Value = pageSize;

        await using var reader = await cmd.ExecuteReaderAsync(ct);

        while (await reader.ReadAsync(ct))
        {
            data.Add(new
            {
                SurveyId = Convert.ToInt64(reader.GetValue(0)),
                EventId = reader.GetInt32(1),
                EventTitle = reader.GetString(2),
                FullName = reader.GetString(3),
                Email = reader.GetString(4),
                Mobile = reader.GetString(5),
                Q1OverallRating = reader.GetInt32(6),
                Q2ContentRating = reader.GetInt32(7),
                Q3HearAboutEvent = reader.GetString(8),
                Q4EventDuration = reader.GetString(9),
                Q5FutureEvents = reader.GetString(10),
                CreatedAt = reader.GetDateTime(11)
            });
        }

        return (totalRecords, data);
    }

    // =============================================
    // 5. ADMIN: EVENT SURVEY ANALYTICS
    // =============================================

    public async Task<object?> GetSurveySummaryAsync(
        Guid adminUserId,
        int eventId,
        CancellationToken ct)
    {
        await using var cn = new SqlConnection(cs);
        await cn.OpenAsync(ct);

        const string sql = @"
            SELECT
                COUNT(*) AS TotalResponses,

                ISNULL(
                    CAST(AVG(CAST(Q1OverallRating AS DECIMAL(10,2)))
                    AS DECIMAL(10,2)), 0
                ) AS AverageOverallRating,

                ISNULL(
                    CAST(AVG(CAST(Q2ContentRating AS DECIMAL(10,2)))
                    AS DECIMAL(10,2)), 0
                ) AS AverageContentRating,

                ISNULL(SUM(CASE WHEN Q1OverallRating >= 4
                    THEN 1 ELSE 0 END), 0) AS SatisfiedCount,

                ISNULL(SUM(CASE WHEN Q3HearAboutEvent = 'Social Media'
                    THEN 1 ELSE 0 END), 0) AS SocialMedia,

                ISNULL(SUM(CASE WHEN Q3HearAboutEvent = 'Friend / Colleague'
                    THEN 1 ELSE 0 END), 0) AS FriendColleague,

                ISNULL(SUM(CASE WHEN Q3HearAboutEvent = 'Email'
                    THEN 1 ELSE 0 END), 0) AS EmailCount,

                ISNULL(SUM(CASE WHEN Q3HearAboutEvent = 'Other'
                    THEN 1 ELSE 0 END), 0) AS OtherCount,

                ISNULL(SUM(CASE WHEN Q4EventDuration = 'Too Short'
                    THEN 1 ELSE 0 END), 0) AS TooShort,

                ISNULL(SUM(CASE WHEN Q4EventDuration = 'Just Right'
                    THEN 1 ELSE 0 END), 0) AS JustRight,

                ISNULL(SUM(CASE WHEN Q4EventDuration = 'Too Long'
                    THEN 1 ELSE 0 END), 0) AS TooLong,

                ISNULL(SUM(CASE WHEN Q5FutureEvents = 'Definitely'
                    THEN 1 ELSE 0 END), 0) AS Definitely,

                ISNULL(SUM(CASE WHEN Q5FutureEvents = 'Maybe'
                    THEN 1 ELSE 0 END), 0) AS Maybe,

                ISNULL(SUM(CASE WHEN Q5FutureEvents = 'No'
                    THEN 1 ELSE 0 END), 0) AS NoCount

            FROM dbo.EventSurveyFeedback
            WHERE AdminUserId = @AdminUserId
              AND EventId = @EventId;";

        await using var cmd = new SqlCommand(sql, cn);

        cmd.Parameters.Add("@AdminUserId",
            SqlDbType.UniqueIdentifier).Value = adminUserId;

        cmd.Parameters.Add("@EventId",
            SqlDbType.Int).Value = eventId;

        await using var r = await cmd.ExecuteReaderAsync(ct);

        if (!await r.ReadAsync(ct))
            return null;

        return new
        {
            TotalResponses = r.GetInt32(0),

            AverageOverallRating = r.GetDecimal(1),
            AverageContentRating = r.GetDecimal(2),

            SatisfiedCount = r.GetInt32(3),

            HearAboutEvent = new
            {
                SocialMedia = r.GetInt32(4),
                FriendColleague = r.GetInt32(5),
                Email = r.GetInt32(6),
                Other = r.GetInt32(7)
            },

            EventDuration = new
            {
                TooShort = r.GetInt32(8),
                JustRight = r.GetInt32(9),
                TooLong = r.GetInt32(10)
            },

            FutureEvents = new
            {
                Definitely = r.GetInt32(11),
                Maybe = r.GetInt32(12),
                No = r.GetInt32(13)
            }
        };


    }
    public async Task<int> GetTotalFeedbackCountAsync(
    CancellationToken ct = default)
    {
        const string sql = @"
        SELECT COUNT(*)
        FROM dbo.EventSurveyFeedback;";

        await using var cn = new SqlConnection(cs);
        await cn.OpenAsync(ct);

        await using var cmd = new SqlCommand(sql, cn);

        return Convert.ToInt32(
            await cmd.ExecuteScalarAsync(ct));
    }
}
