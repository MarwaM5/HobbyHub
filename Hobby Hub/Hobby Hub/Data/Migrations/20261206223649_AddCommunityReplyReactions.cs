using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCommunityReplyReactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommunityReplyReactions",
                columns: table => new
                {
                    ReplyId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityReplyReactions", x => new { x.ReplyId, x.UserId });
                    table.ForeignKey(
                        name: "FK_CommunityReplyReactions_CommunityPostReplies_ReplyId",
                        column: x => x.ReplyId,
                        principalTable: "CommunityPostReplies",
                        principalColumn: "ReplyId");
                    table.ForeignKey(
                        name: "FK_CommunityReplyReactions_UserProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityReplyReactions_UserId",
                table: "CommunityReplyReactions",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommunityReplyReactions");
        }
    }
}
