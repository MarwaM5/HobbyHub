using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingPaymentTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Enrollments",
                columns: table => new
                {
                    EnrollmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    BookedPriceFils = table.Column<long>(type: "bigint", nullable: false),
                    BookedCommissionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    HoldExpiresAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrollments", x => x.EnrollmentId);
                    table.CheckConstraint("CK_Enrollments_Commission", "BookedCommissionPercent BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_Enrollments_PaymentHold", "Status <> 'PendingPayment' OR HoldExpiresAt IS NOT NULL");
                    table.CheckConstraint("CK_Enrollments_Price", "BookedPriceFils >= 0");
                    table.CheckConstraint("CK_Enrollments_Status", "Status IN ('PendingPayment','Confirmed','Expired','PaymentFailed')");
                    table.ForeignKey(
                        name: "FK_Enrollments_Activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "Activities",
                        principalColumn: "ActivityId");
                    table.ForeignKey(
                        name: "FK_Enrollments_UserProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    InvoiceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Status = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    ListingChargeFils = table.Column<long>(type: "bigint", nullable: false),
                    HomepageChargeFils = table.Column<long>(type: "bigint", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    DueAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    OfferId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.InvoiceId);
                    table.CheckConstraint("CK_Invoices_HomepageCharge", "HomepageChargeFils >= 0");
                    table.CheckConstraint("CK_Invoices_ListingCharge", "ListingChargeFils >= 0");
                    table.CheckConstraint("CK_Invoices_Status", "Status IN ('Draft','Issued','Paid','Void')");
                    table.ForeignKey(
                        name: "FK_Invoices_ActivityOffers_OfferId",
                        column: x => x.OfferId,
                        principalTable: "ActivityOffers",
                        principalColumn: "OfferId");
                    table.ForeignKey(
                        name: "FK_Invoices_UserProfiles_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "OrganizerPayouts",
                columns: table => new
                {
                    PayoutId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    RecipientName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    TransferMethod = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    ReceivingProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RecipientAccountNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    AmountFils = table.Column<long>(type: "bigint", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    PaidAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizerPayouts", x => x.PayoutId);
                    table.CheckConstraint("CK_OrganizerPayouts_Amount", "AmountFils > 0");
                    table.CheckConstraint("CK_OrganizerPayouts_Status", "Status IN ('Draft','Ready','Processing','Paid','Failed')");
                    table.CheckConstraint("CK_OrganizerPayouts_TransferMethod", "TransferMethod IN ('Bank','Wallet','CliQ')");
                    table.ForeignKey(
                        name: "FK_OrganizerPayouts_Activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "Activities",
                        principalColumn: "ActivityId");
                    table.ForeignKey(
                        name: "FK_OrganizerPayouts_UserProfiles_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateTable(
                name: "OrganizerPayoutEnrollments",
                columns: table => new
                {
                    PayoutId = table.Column<int>(type: "int", nullable: false),
                    EnrollmentId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizerPayoutEnrollments", x => new { x.PayoutId, x.EnrollmentId });
                    table.ForeignKey(
                        name: "FK_OrganizerPayoutEnrollments_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalTable: "Enrollments",
                        principalColumn: "EnrollmentId");
                    table.ForeignKey(
                        name: "FK_OrganizerPayoutEnrollments_OrganizerPayouts_PayoutId",
                        column: x => x.PayoutId,
                        principalTable: "OrganizerPayouts",
                        principalColumn: "PayoutId");
                });

            migrationBuilder.CreateTable(
                name: "PaymentTransactions",
                columns: table => new
                {
                    TransactionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Purpose = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    EnrollmentId = table.Column<int>(type: "int", nullable: true),
                    InvoiceId = table.Column<int>(type: "int", nullable: true),
                    PayoutId = table.Column<int>(type: "int", nullable: true),
                    Method = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    AmountFils = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    PaymentRequestKey = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    TransferReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PaymentProvider = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ExecutionMode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    ProviderInstructionId = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentTransactions", x => x.TransactionId);
                    table.CheckConstraint("CK_PaymentTransactions_Amount", "AmountFils > 0");
                    table.CheckConstraint("CK_PaymentTransactions_EnrollmentCliQ", "Purpose <> 'EnrollmentPayment' OR (Method = 'CliQ' AND ExecutionMode IN ('Sandbox','Demo'))");
                    table.CheckConstraint("CK_PaymentTransactions_ExecutionMode", "ExecutionMode IN ('Sandbox','Demo','External')");
                    table.CheckConstraint("CK_PaymentTransactions_PaymentOwner", "(Purpose = 'EnrollmentPayment' AND EnrollmentId IS NOT NULL AND InvoiceId IS NULL AND PayoutId IS NULL) OR (Purpose = 'PublicationPayment' AND EnrollmentId IS NULL AND InvoiceId IS NOT NULL AND PayoutId IS NULL) OR (Purpose = 'OrganizerPayout' AND EnrollmentId IS NULL AND InvoiceId IS NULL AND PayoutId IS NOT NULL)");
                    table.CheckConstraint("CK_PaymentTransactions_Purpose", "Purpose IN ('EnrollmentPayment','PublicationPayment','OrganizerPayout')");
                    table.CheckConstraint("CK_PaymentTransactions_Status", "Status IN ('Created','Pending','Succeeded','Failed','Expired','Unknown')");
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalTable: "Enrollments",
                        principalColumn: "EnrollmentId");
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "InvoiceId");
                    table.ForeignKey(
                        name: "FK_PaymentTransactions_OrganizerPayouts_PayoutId",
                        column: x => x.PayoutId,
                        principalTable: "OrganizerPayouts",
                        principalColumn: "PayoutId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_ActivityId",
                table: "Enrollments",
                column: "ActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_UserId_ActivityId",
                table: "Enrollments",
                columns: new[] { "UserId", "ActivityId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CreatedByUserId",
                table: "Invoices",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_InvoiceNumber",
                table: "Invoices",
                column: "InvoiceNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_OfferId",
                table: "Invoices",
                column: "OfferId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizerPayoutEnrollments_EnrollmentId",
                table: "OrganizerPayoutEnrollments",
                column: "EnrollmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizerPayouts_ActivityId",
                table: "OrganizerPayouts",
                column: "ActivityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizerPayouts_CreatedByUserId",
                table: "OrganizerPayouts",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_EnrollmentId",
                table: "PaymentTransactions",
                column: "EnrollmentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_InvoiceId",
                table: "PaymentTransactions",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PaymentRequestKey",
                table: "PaymentTransactions",
                column: "PaymentRequestKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_PayoutId",
                table: "PaymentTransactions",
                column: "PayoutId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrganizerPayoutEnrollments");

            migrationBuilder.DropTable(
                name: "PaymentTransactions");

            migrationBuilder.DropTable(
                name: "Enrollments");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropTable(
                name: "OrganizerPayouts");
        }
    }
}
