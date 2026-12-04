using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orbit.Data.Migrations;

/// <inheritdoc />
public partial class _20261204082605_AddCards : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Cards",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Type = table.Column<int>(type: "int", nullable: false),
                Question = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Answer = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Box = table.Column<int>(type: "int", nullable: false),
                IsRelearning = table.Column<bool>(type: "bit", nullable: false),
                NextReviewDate = table.Column<DateOnly>(type: "date", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IntroducedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                LastReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsArchived = table.Column<bool>(type: "bit", nullable: false),
                ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cards", x => x.Id);
                table.ForeignKey(
                    name: "FK_Cards_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CardOptions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CardId = table.Column<int>(type: "int", nullable: false),
                Text = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CardOptions", x => x.Id);
                table.ForeignKey(
                    name: "FK_CardOptions_Cards_CardId",
                    column: x => x.CardId,
                    principalTable: "Cards",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CardOptions_CardId",
            table: "CardOptions",
            column: "CardId");

        migrationBuilder.CreateIndex(
            name: "IX_Cards_UserId_IsArchived_NextReviewDate",
            table: "Cards",
            columns: new[] { "UserId", "IsArchived", "NextReviewDate" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CardOptions");

        migrationBuilder.DropTable(
            name: "Cards");
    }
}
