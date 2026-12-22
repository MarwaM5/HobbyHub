using Microsoft.EntityFrameworkCore.Migrations;

namespace Hobby_Hub.Data.Migrations;

public partial class AddNotificationReadState : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddColumn<DateTimeOffset>("NotificationsReadThrough", "AspNetUsers",
            type: "datetimeoffset", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn("NotificationsReadThrough", "AspNetUsers");
}
