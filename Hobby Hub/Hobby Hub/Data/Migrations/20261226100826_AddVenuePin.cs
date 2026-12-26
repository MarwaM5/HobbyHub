using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVenuePin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "VenueLatitude",
                table: "Activities",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "VenueLongitude",
                table: "Activities",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Activities_VenuePin",
                table: "Activities",
                sql: "(VenueLatitude IS NULL AND VenueLongitude IS NULL) OR (VenueLatitude BETWEEN -90 AND 90 AND VenueLongitude BETWEEN -180 AND 180 AND VenueLatitude IS NOT NULL AND VenueLongitude IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Activities_VenuePin",
                table: "Activities");

            migrationBuilder.DropColumn(
                name: "VenueLatitude",
                table: "Activities");

            migrationBuilder.DropColumn(
                name: "VenueLongitude",
                table: "Activities");
        }
    }
}
