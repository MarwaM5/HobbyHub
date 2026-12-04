using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityOrganizerTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Organizers",
                columns: table => new
                {
                    OrganizerId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BusinessName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ContactName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Phone = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    PreferredContact = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    PayoutAccountName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PayoutMethod = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    PayoutProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PayoutAccountNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizers", x => x.OrganizerId);
                    table.CheckConstraint("CK_Organizers_PayoutMethod", "PayoutMethod IS NULL OR PayoutMethod IN ('Bank','Wallet','CliQ')");
                    table.CheckConstraint("CK_Organizers_PreferredContact", "PreferredContact IN ('Email','WhatsApp','Phone')");
                });

            migrationBuilder.CreateTable(
                name: "Activities",
                columns: table => new
                {
                    ActivityId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizerId = table.Column<int>(type: "int", nullable: true),
                    HobbyId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    LearningOutcomes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Level = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ActivityType = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    TicketPriceFils = table.Column<long>(type: "bigint", nullable: false),
                    CommissionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Delivery = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    VenueAddress = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ZoomLink = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ZoomMeetingId = table.Column<string>(type: "varchar(11)", unicode: false, maxLength: 11, nullable: true),
                    ZoomPasscode = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    CoverImage = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    PublishAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    BookingClosesAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    IsHomepageFeatured = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activities", x => x.ActivityId);
                    table.CheckConstraint("CK_Activities_ActivityType", "ActivityType IN ('Class','Event','Training')");
                    table.CheckConstraint("CK_Activities_Capacity", "Capacity > 0");
                    table.CheckConstraint("CK_Activities_Commission", "CommissionPercent BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_Activities_Delivery", "Delivery IN ('InPerson','Online')");
                    table.CheckConstraint("CK_Activities_Level", "Level IN ('Beginner','Intermediate','Advanced','AllLevels')");
                    table.CheckConstraint("CK_Activities_PublicationWindow", "PublishAt < BookingClosesAt");
                    table.CheckConstraint("CK_Activities_PublishedOrganizer", "Status <> 'Published' OR OrganizerId IS NOT NULL");
                    table.CheckConstraint("CK_Activities_PublishedVenue", "Status <> 'Published' OR Delivery <> 'InPerson' OR (VenueAddress IS NOT NULL AND LEN(VenueAddress) > 0)");
                    table.CheckConstraint("CK_Activities_PublishedZoom", "Status <> 'Published' OR Delivery <> 'Online' OR (ZoomLink IS NOT NULL AND LEN(ZoomLink) > 0)");
                    table.CheckConstraint("CK_Activities_Status", "Status IN ('Draft','Published','Archived')");
                    table.CheckConstraint("CK_Activities_TicketPrice", "TicketPriceFils >= 0");
                    table.ForeignKey(
                        name: "FK_Activities_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "CategoryId");
                    table.ForeignKey(
                        name: "FK_Activities_Hobbies_HobbyId",
                        column: x => x.HobbyId,
                        principalTable: "Hobbies",
                        principalColumn: "HobbyId");
                    table.ForeignKey(
                        name: "FK_Activities_Organizers_OrganizerId",
                        column: x => x.OrganizerId,
                        principalTable: "Organizers",
                        principalColumn: "OrganizerId");
                    table.ForeignKey(
                        name: "FK_Activities_UserProfiles_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ActivityRequests",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    SubmitterName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SubmitterEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SubmitterPhone = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    SubmittedBusinessName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PreferredContact = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PayoutAccountName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PayoutMethod = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    PayoutProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PayoutAccountNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    AcceptedTermsAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ReviewStatus = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityRequests", x => x.RequestId);
                    table.CheckConstraint("CK_ActivityRequests_PayoutMethod", "PayoutMethod IS NULL OR PayoutMethod IN ('Bank','Wallet','CliQ')");
                    table.CheckConstraint("CK_ActivityRequests_PreferredContact", "PreferredContact IN ('Email','WhatsApp','Phone')");
                    table.CheckConstraint("CK_ActivityRequests_ReviewStatus", "ReviewStatus IN ('Review','AwaitingReply','ChangesRequested','Declined','AwaitingFees','ReadyToPublish','Published')");
                    table.ForeignKey(
                        name: "FK_ActivityRequests_Activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "Activities",
                        principalColumn: "ActivityId");
                });

            migrationBuilder.CreateTable(
                name: "ActivitySessions",
                columns: table => new
                {
                    ActivitySessionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivitySessions", x => x.ActivitySessionId);
                    table.CheckConstraint("CK_ActivitySessions_TimeWindow", "StartsAt < EndsAt");
                    table.ForeignKey(
                        name: "FK_ActivitySessions_Activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "Activities",
                        principalColumn: "ActivityId");
                });

            migrationBuilder.CreateTable(
                name: "ActivityOffers",
                columns: table => new
                {
                    OfferId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    PreparedByUserId = table.Column<int>(type: "int", nullable: false),
                    PreparedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    SentAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    PublishAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    BookingClosesAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    IsHomepageFeatured = table.Column<bool>(type: "bit", nullable: false),
                    TicketPriceFils = table.Column<long>(type: "bigint", nullable: false),
                    CommissionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ListingFeeFils = table.Column<long>(type: "bigint", nullable: false),
                    HomepageFeeFils = table.Column<long>(type: "bigint", nullable: false),
                    ReceivingAccountName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ReceivingMethod = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    ReceivingProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReceivingAccountNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ReplyDecision = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    ReplyChannel = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    ReplyReference = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RepliedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityOffers", x => x.OfferId);
                    table.CheckConstraint("CK_ActivityOffers_Commission", "CommissionPercent BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_ActivityOffers_Fees", "TicketPriceFils >= 0 AND ListingFeeFils >= 0 AND HomepageFeeFils >= 0");
                    table.CheckConstraint("CK_ActivityOffers_HomepageFee", "IsHomepageFeatured = 1 OR HomepageFeeFils = 0");
                    table.CheckConstraint("CK_ActivityOffers_PublicationWindow", "PublishAt < BookingClosesAt");
                    table.CheckConstraint("CK_ActivityOffers_ReceivingMethod", "ReceivingMethod IS NULL OR ReceivingMethod IN ('Bank','Wallet','CliQ')");
                    table.CheckConstraint("CK_ActivityOffers_Reply", "(ReplyDecision IS NULL AND ReplyChannel IS NULL AND ReplyReference IS NULL AND RepliedAt IS NULL) OR (ReplyDecision IS NOT NULL AND ReplyDecision IN ('Accepted','ChangesRequested','Declined') AND ReplyChannel IS NOT NULL AND ReplyChannel IN ('Email','WhatsApp','Phone') AND ReplyReference IS NOT NULL AND SentAt IS NOT NULL AND RepliedAt IS NOT NULL AND RepliedAt >= SentAt)");
                    table.CheckConstraint("CK_ActivityOffers_Version", "VersionNumber > 0");
                    table.ForeignKey(
                        name: "FK_ActivityOffers_ActivityRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "ActivityRequests",
                        principalColumn: "RequestId");
                    table.ForeignKey(
                        name: "FK_ActivityOffers_UserProfiles_PreparedByUserId",
                        column: x => x.PreparedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_CategoryId",
                table: "Activities",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_CreatedByUserId",
                table: "Activities",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_HobbyId",
                table: "Activities",
                column: "HobbyId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_OrganizerId",
                table: "Activities",
                column: "OrganizerId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityOffers_PreparedByUserId",
                table: "ActivityOffers",
                column: "PreparedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityOffers_RequestId_VersionNumber",
                table: "ActivityOffers",
                columns: new[] { "RequestId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityRequests_ActivityId",
                table: "ActivityRequests",
                column: "ActivityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivitySessions_ActivityId_StartsAt",
                table: "ActivitySessions",
                columns: new[] { "ActivityId", "StartsAt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organizers_Email",
                table: "Organizers",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityOffers");

            migrationBuilder.DropTable(
                name: "ActivitySessions");

            migrationBuilder.DropTable(
                name: "ActivityRequests");

            migrationBuilder.DropTable(
                name: "Activities");

            migrationBuilder.DropTable(
                name: "Organizers");
        }
    }
}
