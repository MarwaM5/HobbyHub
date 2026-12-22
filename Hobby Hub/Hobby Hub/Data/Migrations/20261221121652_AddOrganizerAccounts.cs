using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizerAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdentityUserId",
                table: "Organizers",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organizers_IdentityUserId",
                table: "Organizers",
                column: "IdentityUserId",
                unique: true,
                filter: "[IdentityUserId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Organizers_AspNetUsers_IdentityUserId",
                table: "Organizers",
                column: "IdentityUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'ORGANIZER')
                    INSERT INTO AspNetRoles (Id, Name, NormalizedName)
                    VALUES ('hobbyhub-organizer-role', 'Organizer', 'ORGANIZER');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM AspNetRoles WHERE Id = 'hobbyhub-organizer-role'
                AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles WHERE RoleId = 'hobbyhub-organizer-role');
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Organizers_AspNetUsers_IdentityUserId",
                table: "Organizers");

            migrationBuilder.DropIndex(
                name: "IX_Organizers_IdentityUserId",
                table: "Organizers");

            migrationBuilder.DropColumn(
                name: "IdentityUserId",
                table: "Organizers");
        }
    }
}
