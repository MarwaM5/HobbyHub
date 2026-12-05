using Microsoft.EntityFrameworkCore.Migrations;

namespace Hobby_Hub.Data.Migrations;

public partial class UseSpecificDiscoveryChoices : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        using var script = typeof(UseSpecificDiscoveryChoices).Assembly
            .GetManifestResourceStream("HobbyHub.UseSpecificDiscoveryChoices.sql")
            ?? throw new InvalidOperationException("The Discovery question seed script is missing.");
        using var reader = new StreamReader(script);
        migrationBuilder.Sql(reader.ReadToEnd());
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Keep the question bank because administrators may have edited it.
    }
}
