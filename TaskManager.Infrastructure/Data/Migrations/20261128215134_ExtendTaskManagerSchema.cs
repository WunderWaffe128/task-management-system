using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManager.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ExtendTaskManagerSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsCompleted",
                table: "SubTasks");

            migrationBuilder.AddColumn<decimal>(
                name: "ActualHours",
                table: "Tasks",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedHours",
                table: "Tasks",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "TaskId",
                table: "SubTasks",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssigneeId",
                table: "SubTasks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Deadline",
                table: "SubTasks",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "SubTasks",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedHours",
                table: "SubTasks",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "SubTasks",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "To Do");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Organization",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "OwnerId",
                table: "Organization",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OrganizationApplications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedById = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationApplications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationApplications_Organization_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organization",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OrganizationApplications_Users_ReviewedById",
                        column: x => x.ReviewedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OrganizationApplications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProjectMembers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectMembers_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProjectMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Task_ActualHours",
                table: "Tasks",
                sql: "[ActualHours] IS NULL OR [ActualHours] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Task_EstimatedHours",
                table: "Tasks",
                sql: "[EstimatedHours] IS NULL OR [EstimatedHours] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_SubTasks_AssigneeId",
                table: "SubTasks",
                column: "AssigneeId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SubTask_EstimatedHours",
                table: "SubTasks",
                sql: "[EstimatedHours] IS NULL OR [EstimatedHours] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SubTask_Status",
                table: "SubTasks",
                sql: "[Status] IN ('To Do','In Progress','Done')");

            migrationBuilder.Sql("""
                UPDATE [Organization]
                SET [NormalizedName] = UPPER(LTRIM(RTRIM([Name])));
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Organization_NormalizedName",
                table: "Organization",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organization_OwnerId",
                table: "Organization",
                column: "OwnerId",
                unique: true,
                filter: "[OwnerId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationApplications_OrganizationId",
                table: "OrganizationApplications",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationApplications_ReviewedById",
                table: "OrganizationApplications",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationApplications_UserId_OrganizationId",
                table: "OrganizationApplications",
                columns: new[] { "UserId", "OrganizationId" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectMembers_ProjectId_UserId",
                table: "ProjectMembers",
                columns: new[] { "ProjectId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectMembers_UserId",
                table: "ProjectMembers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Organization_Users_OwnerId",
                table: "Organization",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SubTasks_Users_AssigneeId",
                table: "SubTasks",
                column: "AssigneeId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Organization_Users_OwnerId",
                table: "Organization");

            migrationBuilder.DropForeignKey(
                name: "FK_SubTasks_Users_AssigneeId",
                table: "SubTasks");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "OrganizationApplications");

            migrationBuilder.DropTable(
                name: "ProjectMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Task_ActualHours",
                table: "Tasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Task_EstimatedHours",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_SubTasks_AssigneeId",
                table: "SubTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SubTask_EstimatedHours",
                table: "SubTasks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SubTask_Status",
                table: "SubTasks");

            migrationBuilder.DropIndex(
                name: "IX_Organization_NormalizedName",
                table: "Organization");

            migrationBuilder.DropIndex(
                name: "IX_Organization_OwnerId",
                table: "Organization");

            migrationBuilder.DropColumn(
                name: "ActualHours",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "EstimatedHours",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "AssigneeId",
                table: "SubTasks");

            migrationBuilder.DropColumn(
                name: "Deadline",
                table: "SubTasks");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "SubTasks");

            migrationBuilder.DropColumn(
                name: "EstimatedHours",
                table: "SubTasks");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "SubTasks");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Organization");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "Organization");

            migrationBuilder.AlterColumn<int>(
                name: "TaskId",
                table: "SubTasks",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "IsCompleted",
                table: "SubTasks",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
