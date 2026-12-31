using CRUDAppUsingADO.Models;
using Microsoft.Data.SqlClient;
using System.Data;
using static CRUDAppUsingADO.Models.AdminEventSaveDto;

namespace CRUDAppUsingADO.DataAccess
{
    public class AdminEventDAL
    {
        private readonly IConfiguration _configuration;

        public AdminEventDAL(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private SqlConnection GetConnection()
        {
            return new SqlConnection(
                _configuration.GetConnectionString("DefaultConnection"));
        }

        private static object DbValue(object? value)
        {
            return value ?? DBNull.Value;
        }

        private static AdminEventResponseDto Map(SqlDataReader r)
        {
            return new AdminEventResponseDto
            {
                EventId = Convert.ToInt32(r["EventId"]),
                AdminUserId = (Guid)r["AdminUserId"],

                OrganizationName = r["OrganizationName"].ToString()!,
                EventTitle = r["EventTitle"].ToString()!,

                AdvStartDate = Convert.ToDateTime(r["AdvStartDate"]),
                AdvCompletionDate = Convert.ToDateTime(r["AdvCompletionDate"]),
                EventStartDate = Convert.ToDateTime(r["EventStartDate"]),
                EventCompletionDate = Convert.ToDateTime(r["EventCompletionDate"]),

                EventTime = r["EventTime"].ToString()!,
                Venue = r["Venue"].ToString()!,
                City = r["City"].ToString()!,
                State = r["State"].ToString()!,
                Country = r["Country"].ToString()!,

                Image1 = r["Image1"].ToString()!,
                Image2 = r["Image2"] == DBNull.Value ? null : r["Image2"].ToString(),

                AboutEvent = r["AboutEvent"].ToString()!,
                Instructions = r["Instructions"].ToString()!,

                EntryFee = Convert.ToDecimal(r["EntryFee"]),
                PaymentMode = r["PaymentMode"].ToString()!,
                OtherMobileNo = r["OtherMobileNo"] == DBNull.Value
    ? null
    : r["OtherMobileNo"].ToString(),

                GPay = Convert.ToBoolean(r["GPay"]),
                PhonePe = Convert.ToBoolean(r["PhonePe"]),
                Paytm = Convert.ToBoolean(r["Paytm"]),

                UPIID = r["UPIID"] == DBNull.Value ? null : r["UPIID"].ToString(),
                PaymentMobileNo = r["PaymentMobileNo"] == DBNull.Value
                    ? null : r["PaymentMobileNo"].ToString(),
                QRCodeUrl = r["QRCodeUrl"] == DBNull.Value
                    ? null : r["QRCodeUrl"].ToString(),

                BankName = r["BankName"] == DBNull.Value ? null : r["BankName"].ToString(),
                AccountHolderName = r["AccountHolderName"] == DBNull.Value
                    ? null : r["AccountHolderName"].ToString(),
                AccountNumber = r["AccountNumber"] == DBNull.Value
                    ? null : r["AccountNumber"].ToString(),
                IFSCCode = r["IFSCCode"] == DBNull.Value
                    ? null : r["IFSCCode"].ToString(),
                BranchName = r["BranchName"] == DBNull.Value
                    ? null : r["BranchName"].ToString(),

                nBit = Convert.ToBoolean(r["nBit"]),
                nSABit = Convert.ToBoolean(r["nSABit"]),

                CreatedAt = Convert.ToDateTime(r["CreatedAt"]),
                UpdatedAt = r["UpdatedAt"] == DBNull.Value
                    ? null : Convert.ToDateTime(r["UpdatedAt"]),

                BannerImage = r["BannerImage"] == DBNull.Value
    ? null : r["BannerImage"].ToString(),

                RegistrationType = r["RegistrationType"] == DBNull.Value
    ? null : r["RegistrationType"].ToString(),

                IndividualRegistrationLimit =
    r["IndividualRegistrationLimit"] == DBNull.Value
    ? null : Convert.ToInt32(r["IndividualRegistrationLimit"]),

                GroupRegistrationLimit =
    r["GroupRegistrationLimit"] == DBNull.Value
    ? null : Convert.ToInt32(r["GroupRegistrationLimit"]),

                TotalParticipantsInGroup =
    r["TotalParticipantsInGroup"] == DBNull.Value
    ? null : Convert.ToInt32(r["TotalParticipantsInGroup"]),

                AttendanceQRCodeUrl =
    r["AttendanceQRCodeUrl"] == DBNull.Value
        ? null
        : r["AttendanceQRCodeUrl"].ToString(),
            };


        }

        private static void AddEventParameters(SqlCommand cmd, AdminEventSaveDto dto, Guid adminUserId, string image1, string? image2, string? qrCode, string? bannerImage)
        {
            cmd.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier)
                .Value = adminUserId;

            cmd.Parameters.Add("@OrganizationName", SqlDbType.NVarChar, 200)
                .Value = dto.OrganizationName.Trim();

            cmd.Parameters.Add("@EventTitle", SqlDbType.NVarChar, 250)
                .Value = dto.EventTitle.Trim();

            cmd.Parameters.Add("@AdvStartDate", SqlDbType.Date)
                .Value = dto.AdvStartDate.Date;

            cmd.Parameters.Add("@AdvCompletionDate", SqlDbType.Date)
                .Value = dto.AdvCompletionDate.Date;

            cmd.Parameters.Add("@EventStartDate", SqlDbType.Date)
                .Value = dto.EventStartDate.Date;

            cmd.Parameters.Add("@EventCompletionDate", SqlDbType.Date)
                .Value = dto.EventCompletionDate.Date;

            cmd.Parameters.Add("@EventTime", SqlDbType.NVarChar, 100)
                .Value = dto.EventTime.Trim();

            cmd.Parameters.Add("@Venue", SqlDbType.NVarChar, 300)
                .Value = dto.Venue.Trim();

            cmd.Parameters.Add("@City", SqlDbType.NVarChar, 100)
                .Value = dto.City.Trim();

            cmd.Parameters.Add("@State", SqlDbType.NVarChar, 100)
                .Value = dto.State.Trim();

            cmd.Parameters.Add("@Country", SqlDbType.NVarChar, 100)
                .Value = dto.Country.Trim();

            cmd.Parameters.Add("@Image1", SqlDbType.NVarChar, 500)
                .Value = image1;

            cmd.Parameters.Add("@Image2", SqlDbType.NVarChar, 500)
                .Value = DbValue(image2);

            cmd.Parameters.Add("@AboutEvent", SqlDbType.NVarChar, 500)
                .Value = dto.AboutEvent.Trim();

            cmd.Parameters.Add("@Instructions", SqlDbType.NVarChar, 500)
                .Value = dto.Instructions.Trim();

            var fee = cmd.Parameters.Add("@EntryFee", SqlDbType.Decimal);
            fee.Precision = 10;
            fee.Scale = 2;
            fee.Value = dto.EntryFee;

            cmd.Parameters.Add("@PaymentMode", SqlDbType.NVarChar, 20)
                .Value = dto.PaymentMode;

            cmd.Parameters.Add("@GPay", SqlDbType.Bit).Value = dto.GPay;
            cmd.Parameters.Add("@PhonePe", SqlDbType.Bit).Value = dto.PhonePe;
            cmd.Parameters.Add("@Paytm", SqlDbType.Bit).Value = dto.Paytm;

            cmd.Parameters.Add("@UPIID", SqlDbType.NVarChar, 150)
                .Value = DbValue(dto.UPIID);

            cmd.Parameters.Add("@PaymentMobileNo", SqlDbType.NVarChar, 20)
                .Value = DbValue(dto.PaymentMobileNo);

            cmd.Parameters.Add("@QRCodeUrl", SqlDbType.NVarChar, 500)
                .Value = DbValue(qrCode);

            cmd.Parameters.Add("@BankName", SqlDbType.NVarChar, 150)
                .Value = DbValue(dto.BankName);

            cmd.Parameters.Add("@AccountHolderName", SqlDbType.NVarChar, 150)
                .Value = DbValue(dto.AccountHolderName);

            cmd.Parameters.Add("@AccountNumber", SqlDbType.NVarChar, 50)
                .Value = DbValue(dto.AccountNumber);

            cmd.Parameters.Add("@IFSCCode", SqlDbType.NVarChar, 20)
                .Value = DbValue(dto.IFSCCode);

            cmd.Parameters.Add("@BranchName", SqlDbType.NVarChar, 150)
                .Value = DbValue(dto.BranchName);

            cmd.Parameters.Add("@OtherMobileNo", SqlDbType.NVarChar, 40)
    .Value = (object?)dto.OtherMobileNo ?? DBNull.Value;

            cmd.Parameters.Add("@BannerImage", SqlDbType.NVarChar, 500)
    .Value = DbValue(bannerImage);

            cmd.Parameters.Add("@RegistrationType", SqlDbType.NVarChar, 20)
                .Value = (object?)dto.RegistrationType ?? DBNull.Value;

            cmd.Parameters.Add("@IndividualRegistrationLimit", SqlDbType.Int)
                .Value = DbValue(dto.IndividualRegistrationLimit);

            cmd.Parameters.Add("@GroupRegistrationLimit", SqlDbType.Int)
                .Value = DbValue(dto.GroupRegistrationLimit);

            cmd.Parameters.Add("@TotalParticipantsInGroup", SqlDbType.Int)
                .Value = DbValue(dto.TotalParticipantsInGroup);
        }

        public async Task<int> CreateAsync(Guid adminUserId, AdminEventSaveDto dto, string image1, string? image2, string? qrCode, string? bannerImage)
        {
            using var con = GetConnection();

            const string sql = @"
    INSERT INTO dbo.AdminEvents
    (
        AdminUserId, OrganizationName, EventTitle,
        AdvStartDate, AdvCompletionDate,
        EventStartDate, EventCompletionDate, EventTime,
        Venue, City, State, Country,
        Image1, Image2, AboutEvent, Instructions,
        EntryFee, PaymentMode,
        GPay, PhonePe, Paytm, UPIID, PaymentMobileNo,
        QRCodeUrl, BankName, AccountHolderName,
        AccountNumber, IFSCCode, BranchName,
        nBit, nSABit, OtherMobileNo, BannerImage, RegistrationType, IndividualRegistrationLimit, GroupRegistrationLimit, TotalParticipantsInGroup
    )
    VALUES
    (
        @AdminUserId, @OrganizationName, @EventTitle,
        @AdvStartDate, @AdvCompletionDate,
        @EventStartDate, @EventCompletionDate, @EventTime,
        @Venue, @City, @State, @Country,
        @Image1, @Image2, @AboutEvent, @Instructions,
        @EntryFee, @PaymentMode,
        @GPay, @PhonePe, @Paytm, @UPIID, @PaymentMobileNo,
        @QRCodeUrl, @BankName, @AccountHolderName,
        @AccountNumber, @IFSCCode, @BranchName,
        1, 1, @OtherMobileNo, @BannerImage, @RegistrationType, @IndividualRegistrationLimit, @GroupRegistrationLimit, @TotalParticipantsInGroup
    );

    SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using var cmd = new SqlCommand(sql, con);

            AddEventParameters(cmd, dto, adminUserId, image1, image2, qrCode, bannerImage);

            await con.OpenAsync();

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }


        public async Task<AdminEventResponseDto?> GetByIdAsync(int eventId, Guid adminUserId)
        {
            using var con = GetConnection();

            const string sql = @"
        SELECT *
        FROM dbo.AdminEvents
        WHERE EventId = @EventId
          AND AdminUserId = @AdminUserId;";

            using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;
            cmd.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier).Value = adminUserId;
            await con.OpenAsync();
            AdminEventResponseDto? result;
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                result = await reader.ReadAsync() ? Map(reader) : null;
            }

            if (result == null)
                return null;

            result.Domains = await GetDomainsAsync(eventId);
            return result;
        }



        public async Task<List<AdminEventResponseDto>> GetAllByAdminAsync(Guid adminUserId)
        {
            var list = new List<AdminEventResponseDto>();

            using var con = GetConnection();

            const string sql = @"
        SELECT *
        FROM dbo.AdminEvents
        WHERE AdminUserId = @AdminUserId
        ORDER BY CreatedAt DESC;";

            using var cmd = new SqlCommand(sql, con);

            cmd.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier).Value = adminUserId;

            await con.OpenAsync();

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    list.Add(Map(reader));
                }
            }

            // Load domains after closing the main reader.
            foreach (var item in list)
            {
                item.Domains = await GetDomainsAsync(item.EventId);
            }

            return list;
        }


        public async Task<bool> UpdateAsync(int eventId, Guid adminUserId, AdminEventSaveDto dto, string image1, string? image2, string? qrCode, string? bannerImage)
        {
            using var con = GetConnection();

            const string sql = @"
                UPDATE dbo.AdminEvents
                SET
                    OrganizationName = @OrganizationName,
                    EventTitle = @EventTitle,
                    AdvStartDate = @AdvStartDate,
                    AdvCompletionDate = @AdvCompletionDate,
                    EventStartDate = @EventStartDate,
                    EventCompletionDate = @EventCompletionDate,
                    EventTime = @EventTime,
                    Venue = @Venue,
                    City = @City,
                    State = @State,
                    Country = @Country,
                    Image1 = @Image1,
                    Image2 = @Image2,
                    AboutEvent = @AboutEvent,
                    Instructions = @Instructions,
                    EntryFee = @EntryFee,
                    PaymentMode = @PaymentMode,
                    GPay = @GPay,
                    PhonePe = @PhonePe,
                    Paytm = @Paytm,
                    UPIID = @UPIID,
                    PaymentMobileNo = @PaymentMobileNo,
                    QRCodeUrl = @QRCodeUrl,
                    BankName = @BankName,
                    AccountHolderName = @AccountHolderName,
                    AccountNumber = @AccountNumber,
                    IFSCCode = @IFSCCode,
                    BranchName = @BranchName,
                    UpdatedAt = SYSUTCDATETIME(),
                    OtherMobileNo=@OtherMobileNo,
                    BannerImage = @BannerImage,
                    RegistrationType = @RegistrationType,
                    IndividualRegistrationLimit = @IndividualRegistrationLimit,
                    GroupRegistrationLimit = @GroupRegistrationLimit,
                    TotalParticipantsInGroup = @TotalParticipantsInGroup
                WHERE EventId = @EventId
                  AND AdminUserId = @AdminUserId;

                SELECT @@ROWCOUNT;";

            using var cmd = new SqlCommand(sql, con);
            AddEventParameters(cmd, dto, adminUserId, image1, image2, qrCode, bannerImage);
            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;
            await con.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }


        public async Task SaveDomainsAsync(
            int eventId,
            List<AdminEventDomainDto>? domains)
        {
            domains ??= new List<AdminEventDomainDto>();

            if (domains.Count > 12)
                throw new InvalidOperationException(
                    "Maximum 12 domains are allowed.");

            // Validate before modifying existing records.
            foreach (var domain in domains)
            {
                if (domain == null ||
                    string.IsNullOrWhiteSpace(domain.DomainName) ||
                    string.IsNullOrWhiteSpace(domain.InchargeName) ||
                    string.IsNullOrWhiteSpace(domain.InchargeMobileNo))
                {
                    throw new InvalidOperationException(
                        "Domain name, incharge name and mobile number are required.");
                }
            }

            using var con = GetConnection();
            await con.OpenAsync();

            using var transaction = await con.BeginTransactionAsync();

            try
            {
                const string deleteSql = @"
            DELETE FROM dbo.AdminEventDomains
            WHERE EventId = @EventId;";

                using (var deleteCmd = new SqlCommand(
                    deleteSql, con, (SqlTransaction)transaction))
                {
                    deleteCmd.Parameters.Add("@EventId", SqlDbType.Int)
                        .Value = eventId;

                    await deleteCmd.ExecuteNonQueryAsync();
                }

                const string insertSql = @"
            INSERT INTO dbo.AdminEventDomains
            (
                EventId,
                DomainName,
                InchargeName,
                InchargeMobileNo
            )
            VALUES
            (
                @EventId,
                @DomainName,
                @InchargeName,
                @InchargeMobileNo
            );";

                foreach (var domain in domains)
                {
                    using var cmd = new SqlCommand(
                        insertSql, con, (SqlTransaction)transaction);

                    cmd.Parameters.Add("@EventId", SqlDbType.Int)
                        .Value = eventId;

                    cmd.Parameters.Add("@DomainName", SqlDbType.NVarChar, 150)
                        .Value = domain.DomainName.Trim();

                    cmd.Parameters.Add("@InchargeName", SqlDbType.NVarChar, 150)
                        .Value = domain.InchargeName.Trim();

                    cmd.Parameters.Add("@InchargeMobileNo", SqlDbType.NVarChar, 20)
                        .Value = domain.InchargeMobileNo.Trim();

                    await cmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }


        public async Task<List<AdminEventDomainDto>> GetDomainsAsync(int eventId)
        {
            var domains = new List<AdminEventDomainDto>();

            const string sql = @"
        SELECT DomainId, DomainName, InchargeName, InchargeMobileNo
        FROM dbo.AdminEventDomains
        WHERE EventId = @EventId
        ORDER BY DomainId;";

            using var con = GetConnection();
            using var cmd = new SqlCommand(sql, con);

            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

            await con.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                domains.Add(new AdminEventDomainDto
                {
                    DomainId = reader["DomainId"] == DBNull.Value
                        ? null : Convert.ToInt32(reader["DomainId"]),

                    DomainName = reader["DomainName"]?.ToString() ?? "",

                    InchargeName = reader["InchargeName"]?.ToString() ?? "",

                    InchargeMobileNo =
                        reader["InchargeMobileNo"]?.ToString() ?? ""
                });
            }

            return domains;
        }


        public async Task<bool> UpdateAdminStatusAsync(int eventId, Guid adminUserId, bool enabled)
        {
            using var con = GetConnection();

            const string sql = @"
                UPDATE dbo.AdminEvents
                SET nBit = @nBit,
                    UpdatedAt = SYSUTCDATETIME()
                WHERE EventId = @EventId
                  AND AdminUserId = @AdminUserId;

                SELECT @@ROWCOUNT;";

            using var cmd = new SqlCommand(sql, con);

            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;
            cmd.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier)
                .Value = adminUserId;
            cmd.Parameters.Add("@nBit", SqlDbType.Bit).Value = enabled;

            await con.OpenAsync();

            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }

        public async Task<bool> UpdateSuperAdminStatusAsync(int eventId, bool enabled)
        {
            using var con = GetConnection();
            const string sql = @"
        UPDATE dbo.AdminEvents
        SET nSABit = @nSABit,
            UpdatedAt = SYSUTCDATETIME()
        WHERE EventId = @EventId;

        SELECT @@ROWCOUNT;";

            using var cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;
            cmd.Parameters.Add("@nSABit", SqlDbType.Bit).Value = enabled;
            await con.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }


        public async Task<List<AdminEventResponseDto>> GetPublicEventsAsync()
        {
            var list = new List<AdminEventResponseDto>();

            using var con = GetConnection();

            const string sql = @"
        SELECT *
        FROM dbo.AdminEvents
        WHERE nBit = 1
          AND nSABit = 1
          AND AdvStartDate <= CAST(GETDATE() AS DATE)
          AND AdvCompletionDate >= CAST(GETDATE() AS DATE)
          AND EventCompletionDate >= CAST(GETDATE() AS DATE)
          AND EventCompletionDate >= EventStartDate
        ORDER BY EventStartDate ASC;";

            using var cmd = new SqlCommand(sql, con);

            await con.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
                list.Add(Map(reader));

            foreach (var item in list)
            {
                item.Domains = await GetDomainsAsync(item.EventId);
            }

            return list;
        }

        public async Task<AdminEventResponseDto?> GetPublicEventByIdAsync(int eventId)
        {
            using var con = GetConnection();

            const string sql = @"
        SELECT *
        FROM dbo.AdminEvents
        WHERE EventId = @EventId
          AND nBit = 1
          AND nSABit = 1
          AND AdvStartDate <= CAST(GETDATE() AS DATE)
          AND AdvCompletionDate >= CAST(GETDATE() AS DATE)
          AND EventCompletionDate >= CAST(GETDATE() AS DATE)
          AND EventCompletionDate >= EventStartDate;";

            using var cmd = new SqlCommand(sql, con);

            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

            await con.OpenAsync();

            AdminEventResponseDto? result;

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                result = await reader.ReadAsync() ? Map(reader) : null;
            }

            if (result == null)
                return null;

            result.GalleryImages = await GetGalleryImagesAsync(eventId);

            result.Domains = await GetDomainsAsync(eventId);

            return result;
        }


        public async Task UpdateAttendanceQRCodeUrlAsync(int eventId, string qrCodeUrl)
        {
            using var con = GetConnection();

            const string sql = @"
        UPDATE dbo.AdminEvents
        SET AttendanceQRCodeUrl = @QRCodeUrl
        WHERE EventId = @EventId;";

            using var cmd = new SqlCommand(sql, con);

            cmd.Parameters.Add("@EventId", SqlDbType.Int)
                .Value = eventId;

            cmd.Parameters.Add("@QRCodeUrl", SqlDbType.NVarChar, 500)
                .Value = qrCodeUrl;

            await con.OpenAsync();

            await cmd.ExecuteNonQueryAsync();
        }


        // =============================================
        // GET GALLERY IMAGES FOR AN EVENT
        // =============================================
        //public async Task<List<string>> GetGalleryImagesAsync(int eventId)
        //{
        //    var images = new List<string>();

        //    const string sql = @"
        //SELECT ImageUrl
        //FROM dbo.EventGalleryImages
        //WHERE EventId = @EventId
        //ORDER BY SortOrder, GalleryImageId;";

        //    using var con = GetConnection();
        //    using var cmd = new SqlCommand(sql, con);

        //    cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

        //    await con.OpenAsync();

        //    using var reader = await cmd.ExecuteReaderAsync();

        //    while (await reader.ReadAsync())
        //    {
        //        if (reader["ImageUrl"] != DBNull.Value)
        //            images.Add(reader["ImageUrl"].ToString()!);
        //    }

        //    return images;
        //}


        public async Task<List<string>> GetGalleryImagesAsync(int eventId)
        {
            var images = new List<string>();

            const string sql = @"
        SELECT ImagePath
        FROM dbo.EventGalleryImages
        WHERE EventId = @EventId
        ORDER BY GalleryImageId;";

            using var con = GetConnection();
            using var cmd = new SqlCommand(sql, con);

            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

            await con.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                if (!reader.IsDBNull(0))
                    images.Add(reader.GetString(0));
            }

            return images;
        }


        // =============================================
        // COUNT EXISTING GALLERY IMAGES
        // =============================================
        public async Task<int> GetGalleryImageCountAsync(int eventId)
        {
            const string sql = @"
        SELECT COUNT(*)
        FROM dbo.EventGalleryImages
        WHERE EventId = @EventId;";

            using var con = GetConnection();
            using var cmd = new SqlCommand(sql, con);

            cmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

            await con.OpenAsync();

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        // =============================================
        // INSERT GALLERY IMAGE PATHS
        // =============================================

        public async Task AddGalleryImagesAsync(
            int eventId,
            Guid adminUserId,
            List<(string ImageName, string ImagePath)> images)
        {
            if (images == null || images.Count == 0)
                return;

            using var con = GetConnection();
            await con.OpenAsync();

            using var transaction = await con.BeginTransactionAsync();

            try
            {
                const string countSql = @"
            SELECT COUNT(*)
            FROM dbo.EventGalleryImages WITH (UPDLOCK, HOLDLOCK)
            WHERE EventId = @EventId;";

                using (var countCmd = new SqlCommand(
                    countSql, con, (SqlTransaction)transaction))
                {
                    countCmd.Parameters.Add("@EventId", SqlDbType.Int).Value = eventId;

                    int existingCount =
                        Convert.ToInt32(await countCmd.ExecuteScalarAsync());

                    if (existingCount + images.Count > 12)
                        throw new InvalidOperationException(
                            "Maximum 12 gallery images are allowed per event.");
                }

                const string insertSql = @"
            INSERT INTO dbo.EventGalleryImages
            (
                EventId,
                AdminUserId,
                ImageName,
                ImagePath
            )
            VALUES
            (
                @EventId,
                @AdminUserId,
                @ImageName,
                @ImagePath
            );";

                foreach (var image in images)
                {
                    using var cmd = new SqlCommand(
                        insertSql, con, (SqlTransaction)transaction);

                    cmd.Parameters.Add("@EventId", SqlDbType.Int)
                        .Value = eventId;

                    cmd.Parameters.Add("@AdminUserId", SqlDbType.UniqueIdentifier)
                        .Value = adminUserId;

                    cmd.Parameters.Add("@ImageName", SqlDbType.NVarChar, 255)
                        .Value = image.ImageName;

                    cmd.Parameters.Add("@ImagePath", SqlDbType.NVarChar, 1000)
                        .Value = image.ImagePath;

                    await cmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<int> GetTotalEventsCountAsync()
        {
            using SqlConnection con = new SqlConnection(
                _configuration.GetConnectionString("DefaultConnection"));

            const string query = @"
        SELECT COUNT(*)
        FROM dbo.AdminEvents;";

            await con.OpenAsync();

            using SqlCommand cmd = new SqlCommand(query, con);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }
    }
}