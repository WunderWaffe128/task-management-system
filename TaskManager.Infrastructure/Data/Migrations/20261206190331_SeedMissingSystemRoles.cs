using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedMissingSystemRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO [Roles] ([Name])
                SELECT [Source].[Name]
                FROM (VALUES
                    (N'Applicant'),
                    (N'Admin'),
                    (N'Manager'),
                    (N'Developer'),
                    (N'Director')
                ) AS [Source]([Name])
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM [Roles] AS [Existing]
                    WHERE [Existing].[Name] = [Source].[Name]
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Existing roles may be referenced by users, so rollback intentionally keeps them.
        }
    }
}
