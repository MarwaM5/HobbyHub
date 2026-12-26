using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizerUpdates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrganizerUpdates",
                columns: table => new
                {
                    UpdateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizerId = table.Column<int>(type: "int", nullable: false),
                    RequestId = table.Column<int>(type: "int", nullable: true),
                    ContactMessageId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizerUpdates", x => x.UpdateId);
                    table.CheckConstraint("CK_OrganizerUpdates_Kind", "(Kind = 'Answer' AND ContactMessageId IS NOT NULL AND RequestId IS NULL) OR (Kind IN ('Message','Closed') AND RequestId IS NOT NULL AND ContactMessageId IS NULL)");
                    table.ForeignKey(
                        name: "FK_OrganizerUpdates_ActivityRequests_RequestId",
                        column: x => x.RequestId,
                        principalTable: "ActivityRequests",
                        principalColumn: "RequestId");
                    table.ForeignKey(
                        name: "FK_OrganizerUpdates_ContactMessages_ContactMessageId",
                        column: x => x.ContactMessageId,
                        principalTable: "ContactMessages",
                        principalColumn: "MessageId");
                    table.ForeignKey(
                        name: "FK_OrganizerUpdates_Organizers_OrganizerId",
                        column: x => x.OrganizerId,
                        principalTable: "Organizers",
                        principalColumn: "OrganizerId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizerUpdates_ContactMessageId",
                table: "OrganizerUpdates",
                column: "ContactMessageId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizerUpdates_OrganizerId_CreatedAt",
                table: "OrganizerUpdates",
                columns: new[] { "OrganizerId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizerUpdates_RequestId",
                table: "OrganizerUpdates",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizerUpdates_SubmissionId",
                table: "OrganizerUpdates",
                column: "SubmissionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrganizerUpdates");
        }
    }
}
