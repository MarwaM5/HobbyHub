using Microsoft.EntityFrameworkCore.Migrations;

namespace Hobby_Hub.Data.Migrations;

public partial class AddOrganizerOfferReplies : Migration
{
    private const string ReplyConstraint = "CK_ActivityOffers_Reply";
    private const string OfferTable = "ActivityOffers";

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(ReplyConstraint, OfferTable);
        migrationBuilder.AddCheckConstraint(ReplyConstraint, OfferTable,
            "(ReplyDecision IS NULL AND ReplyChannel IS NULL AND ReplyReference IS NULL AND RepliedAt IS NULL) OR (ReplyDecision IS NOT NULL AND ReplyDecision IN ('Accepted','ChangesRequested','Declined') AND ReplyChannel IS NOT NULL AND ReplyChannel IN ('Email','WhatsApp','Phone','Portal') AND ReplyReference IS NOT NULL AND SentAt IS NOT NULL AND RepliedAt IS NOT NULL AND RepliedAt >= SentAt)");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(ReplyConstraint, OfferTable);
        migrationBuilder.AddCheckConstraint(ReplyConstraint, OfferTable,
            "(ReplyDecision IS NULL AND ReplyChannel IS NULL AND ReplyReference IS NULL AND RepliedAt IS NULL) OR (ReplyDecision IS NOT NULL AND ReplyDecision IN ('Accepted','ChangesRequested','Declined') AND ReplyChannel IS NOT NULL AND ReplyChannel IN ('Email','WhatsApp','Phone') AND ReplyReference IS NOT NULL AND SentAt IS NOT NULL AND RepliedAt IS NOT NULL AND RepliedAt >= SentAt)");
    }
}
