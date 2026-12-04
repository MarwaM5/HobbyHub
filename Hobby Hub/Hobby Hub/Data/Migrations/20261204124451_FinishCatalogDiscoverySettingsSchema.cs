using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinishCatalogDiscoverySettingsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_EnrollmentId",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_InvoiceId",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_PayoutId",
                table: "PaymentTransactions");

            migrationBuilder.AddColumn<bool>(
                name: "CanStartAtHome",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "HomeImagePath",
                table: "Hobbies",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IconKey",
                table: "Hobbies",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsCompetitive",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsLongFirstSession",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsOtherPeople",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SupportsOccasionalPractice",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SupportsOutingPractice",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SupportsRegularPractice",
                table: "Hobbies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ContactMessages",
                columns: table => new
                {
                    MessageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    SenderName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SenderEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SubjectOrTopic = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactMessages", x => x.MessageId);
                    table.CheckConstraint("CK_ContactMessages_Status", "Status IN ('New','Read','Archived')");
                    table.ForeignKey(
                        name: "FK_ContactMessages_UserProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "ContentBlocks",
                columns: table => new
                {
                    ContentBlockId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BlockKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PageKey = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    BlockType = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BodyText = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImagePath = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentBlocks", x => x.ContentBlockId);
                    table.CheckConstraint("CK_ContentBlocks_Type", "BlockType IN ('Text','Image','FAQ')");
                    table.ForeignKey(
                        name: "FK_ContentBlocks_UserProfiles_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "DiscoveryQuestions",
                columns: table => new
                {
                    QuestionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuestionCode = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Prompt = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    QuestionType = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    QuestionRole = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscoveryQuestions", x => x.QuestionId);
                    table.CheckConstraint("CK_DiscoveryQuestions_Role", "QuestionRole IN ('Interest','Context')");
                    table.CheckConstraint("CK_DiscoveryQuestions_SortOrder", "SortOrder >= 0");
                    table.CheckConstraint("CK_DiscoveryQuestions_Type", "QuestionType IN ('Rating','Single','Multi')");
                });

            migrationBuilder.CreateTable(
                name: "PlatformSettings",
                columns: table => new
                {
                    SettingsId = table.Column<byte>(type: "tinyint", nullable: false),
                    SiteName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Tagline = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContactEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ContactPhone = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    WhatsAppNumber = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    PrimaryColor = table.Column<string>(type: "char(7)", nullable: false),
                    SecondaryColor = table.Column<string>(type: "char(7)", nullable: false),
                    BackgroundColor = table.Column<string>(type: "char(7)", nullable: false),
                    TextColor = table.Column<string>(type: "char(7)", nullable: false),
                    SuccessColor = table.Column<string>(type: "char(7)", nullable: false),
                    WarningColor = table.Column<string>(type: "char(7)", nullable: false),
                    ErrorColor = table.Column<string>(type: "char(7)", nullable: false),
                    InfoColor = table.Column<string>(type: "char(7)", nullable: false),
                    DefaultCommissionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    FreeListingDailyFils = table.Column<long>(type: "bigint", nullable: false),
                    HomepageDailyFils = table.Column<long>(type: "bigint", nullable: false),
                    DiscoveryRevision = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ReceivingAccountName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ReceivingMethod = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    ReceivingProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReceivingAccountNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformSettings", x => x.SettingsId);
                    table.CheckConstraint("CK_PlatformSettings_Commission", "DefaultCommissionPercent BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_PlatformSettings_DiscoveryRevision", "DiscoveryRevision > 0");
                    table.CheckConstraint("CK_PlatformSettings_HomepageFee", "HomepageDailyFils >= 0");
                    table.CheckConstraint("CK_PlatformSettings_ListingFee", "FreeListingDailyFils >= 0");
                    table.CheckConstraint("CK_PlatformSettings_ReceivingMethod", "ReceivingMethod IS NULL OR ReceivingMethod IN ('Bank','Wallet','CliQ')");
                    table.CheckConstraint("CK_PlatformSettings_Singleton", "SettingsId = 1");
                    table.ForeignKey(
                        name: "FK_PlatformSettings_UserProfiles_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "SavedHobbies",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    HobbyId = table.Column<int>(type: "int", nullable: false),
                    SavedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedHobbies", x => new { x.UserId, x.HobbyId });
                    table.ForeignKey(
                        name: "FK_SavedHobbies_Hobbies_HobbyId",
                        column: x => x.HobbyId,
                        principalTable: "Hobbies",
                        principalColumn: "HobbyId");
                    table.ForeignKey(
                        name: "FK_SavedHobbies_UserProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "DiscoveryOptions",
                columns: table => new
                {
                    OptionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    OptionCode = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    IsExclusive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Meaning = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscoveryOptions", x => x.OptionId);
                    table.CheckConstraint("CK_DiscoveryOptions_Meaning", "Meaning IN ('Positive','Negative','Unknown','Preference')");
                    table.CheckConstraint("CK_DiscoveryOptions_SortOrder", "SortOrder >= 0");
                    table.ForeignKey(
                        name: "FK_DiscoveryOptions_DiscoveryQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "DiscoveryQuestions",
                        principalColumn: "QuestionId");
                });

            migrationBuilder.CreateTable(
                name: "DiscoveryOptionHobbies",
                columns: table => new
                {
                    OptionId = table.Column<int>(type: "int", nullable: false),
                    HobbyId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscoveryOptionHobbies", x => new { x.OptionId, x.HobbyId });
                    table.ForeignKey(
                        name: "FK_DiscoveryOptionHobbies_DiscoveryOptions_OptionId",
                        column: x => x.OptionId,
                        principalTable: "DiscoveryOptions",
                        principalColumn: "OptionId");
                    table.ForeignKey(
                        name: "FK_DiscoveryOptionHobbies_Hobbies_HobbyId",
                        column: x => x.HobbyId,
                        principalTable: "Hobbies",
                        principalColumn: "HobbyId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_EnrollmentId_Filtered",
                table: "PaymentTransactions",
                column: "EnrollmentId",
                unique: true,
                filter: "Status = 'Succeeded' AND EnrollmentId IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_InvoiceId_Filtered",
                table: "PaymentTransactions",
                column: "InvoiceId",
                unique: true,
                filter: "Status = 'Succeeded' AND InvoiceId IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PayoutId_Filtered",
                table: "PaymentTransactions",
                column: "PayoutId",
                unique: true,
                filter: "Status = 'Succeeded' AND PayoutId IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ContactMessages_UserId",
                table: "ContactMessages",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ContentBlocks_BlockKey",
                table: "ContentBlocks",
                column: "BlockKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContentBlocks_UpdatedByUserId",
                table: "ContentBlocks",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscoveryOptionHobbies_HobbyId",
                table: "DiscoveryOptionHobbies",
                column: "HobbyId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscoveryOptions_QuestionId_OptionCode",
                table: "DiscoveryOptions",
                columns: new[] { "QuestionId", "OptionCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscoveryQuestions_QuestionCode",
                table: "DiscoveryQuestions",
                column: "QuestionCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlatformSettings_UpdatedByUserId",
                table: "PlatformSettings",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SavedHobbies_HobbyId",
                table: "SavedHobbies",
                column: "HobbyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContactMessages");

            migrationBuilder.DropTable(
                name: "ContentBlocks");

            migrationBuilder.DropTable(
                name: "DiscoveryOptionHobbies");

            migrationBuilder.DropTable(
                name: "PlatformSettings");

            migrationBuilder.DropTable(
                name: "SavedHobbies");

            migrationBuilder.DropTable(
                name: "DiscoveryOptions");

            migrationBuilder.DropTable(
                name: "DiscoveryQuestions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_EnrollmentId_Filtered",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_InvoiceId_Filtered",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_PayoutId_Filtered",
                table: "PaymentTransactions");

            migrationBuilder.DropColumn(
                name: "CanStartAtHome",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "HomeImagePath",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "IconKey",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "IsCompetitive",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "NeedsLongFirstSession",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "NeedsOtherPeople",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "SupportsOccasionalPractice",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "SupportsOutingPractice",
                table: "Hobbies");

            migrationBuilder.DropColumn(
                name: "SupportsRegularPractice",
                table: "Hobbies");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_EnrollmentId",
                table: "PaymentTransactions",
                column: "EnrollmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_InvoiceId",
                table: "PaymentTransactions",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PayoutId",
                table: "PaymentTransactions",
                column: "PayoutId");
        }
    }
}
