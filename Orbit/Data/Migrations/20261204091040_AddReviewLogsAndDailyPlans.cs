using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orbit.Data.Migrations;

/// <inheritdoc />
public partial class _20261204091040_AddReviewLogsAndDailyPlans : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DailyPlans",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                AppDate = table.Column<DateOnly>(type: "date", nullable: false),
                Goal = table.Column<int>(type: "int", nullable: false),
                NewCardsIntroduced = table.Column<int>(type: "int", nullable: false),
                ExtraNewIntroduced = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DailyPlans", x => x.Id);
                table.ForeignKey(
                    name: "FK_DailyPlans_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ReviewLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CardId = table.Column<int>(type: "int", nullable: false),
                AnsweredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                AppDate = table.Column<DateOnly>(type: "date", nullable: false),
                WasCorrect = table.Column<bool>(type: "bit", nullable: false),
                BoxBefore = table.Column<int>(type: "int", nullable: false),
                BoxAfter = table.Column<int>(type: "int", nullable: false),
                Source = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReviewLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReviewLogs_Cards_CardId",
                    column: x => x.CardId,
                    principalTable: "Cards",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DailyPlans_UserId_AppDate",
            table: "DailyPlans",
            columns: new[] { "UserId", "AppDate" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ReviewLogs_AppDate",
            table: "ReviewLogs",
            column: "AppDate");

        migrationBuilder.CreateIndex(
            name: "IX_ReviewLogs_CardId",
            table: "ReviewLogs",
            column: "CardId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DailyPlans");

        migrationBuilder.DropTable(
            name: "ReviewLogs");
    }
}
