using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AllowPayPalPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentTransactions_EnrollmentCliQ",
                table: "PaymentTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrganizerPayouts_TransferMethod",
                table: "OrganizerPayouts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentTransactions_EnrollmentMethod",
                table: "PaymentTransactions",
                sql: "Purpose <> 'EnrollmentPayment' OR (Method IN ('CliQ','PayPal') AND ExecutionMode IN ('Sandbox','Demo'))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrganizerPayouts_TransferMethod",
                table: "OrganizerPayouts",
                sql: "TransferMethod IN ('Bank','Wallet','CliQ','PayPal')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentTransactions_EnrollmentMethod",
                table: "PaymentTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrganizerPayouts_TransferMethod",
                table: "OrganizerPayouts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentTransactions_EnrollmentCliQ",
                table: "PaymentTransactions",
                sql: "Purpose <> 'EnrollmentPayment' OR (Method = 'CliQ' AND ExecutionMode IN ('Sandbox','Demo'))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrganizerPayouts_TransferMethod",
                table: "OrganizerPayouts",
                sql: "TransferMethod IN ('Bank','Wallet','CliQ')");
        }
    }
}
