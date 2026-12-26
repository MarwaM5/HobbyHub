using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hobby_Hub.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCommunityPhotosAndReactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CommunityPosts_Status",
                table: "CommunityPosts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CommunityPostReplies_Status",
                table: "CommunityPostReplies");

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "PostReactions",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "Helpful");

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "CommunityReplyReactions",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "Helpful");

            migrationBuilder.AddColumn<string>(
                name: "ImageFile",
                table: "CommunityPosts",
                type: "varchar(40)",
                unicode: false,
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageFile",
                table: "CommunityPostReplies",
                type: "varchar(40)",
                unicode: false,
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PostReactions_Kind",
                table: "PostReactions",
                sql: "Kind IN ('Love','Clap','Laugh','Helpful','Fire')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CommunityReplyReactions_Kind",
                table: "CommunityReplyReactions",
                sql: "Kind IN ('Love','Clap','Laugh','Helpful','Fire')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CommunityPosts_Status",
                table: "CommunityPosts",
                sql: "Status IN ('Visible','Hidden','Removed')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CommunityPostReplies_Status",
                table: "CommunityPostReplies",
                sql: "Status IN ('Visible','Hidden','Removed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PostReactions_Kind",
                table: "PostReactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CommunityReplyReactions_Kind",
                table: "CommunityReplyReactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CommunityPosts_Status",
                table: "CommunityPosts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CommunityPostReplies_Status",
                table: "CommunityPostReplies");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "PostReactions");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "CommunityReplyReactions");

            migrationBuilder.DropColumn(
                name: "ImageFile",
                table: "CommunityPosts");

            migrationBuilder.DropColumn(
                name: "ImageFile",
                table: "CommunityPostReplies");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CommunityPosts_Status",
                table: "CommunityPosts",
                sql: "Status IN ('Visible','Hidden')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CommunityPostReplies_Status",
                table: "CommunityPostReplies",
                sql: "Status IN ('Visible','Hidden')");
        }
    }
}
