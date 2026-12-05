using Microsoft.EntityFrameworkCore.Migrations;

namespace Hobby_Hub.Data.Migrations;

public partial class AssignHomepageHobbyImages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        using var script = typeof(AssignHomepageHobbyImages).Assembly
            .GetManifestResourceStream("HobbyHub.SeedHomepageImages.sql")
            ?? throw new InvalidOperationException("The homepage image seed script is missing.");
        using var reader = new StreamReader(script);
        migrationBuilder.Sql(reader.ReadToEnd());
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Keep assigned images because admins may have selected the same files.
    }
}
