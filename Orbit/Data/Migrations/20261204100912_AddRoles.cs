using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Orbit.Data.Migrations;

/// <inheritdoc />
public partial class _20261204100912_AddRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "AspNetRoles",
            columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
            values: new object[,]
            {
                { "69d3f416-9a78-428b-9167-8da35bb821ab", "69d3f416-9a78-428b-9167-8da35bb821ab", "Trial", "TRIAL" },
                { "95f2fa88-03b8-41dd-be92-d2076f1e0052", "95f2fa88-03b8-41dd-be92-d2076f1e0052", "User", "USER" },
                { "ac5879ee-e874-448d-8625-1050852a7da9", "ac5879ee-e874-448d-8625-1050852a7da9", "Admin", "ADMIN" }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "AspNetRoles",
            keyColumn: "Id",
            keyValue: "69d3f416-9a78-428b-9167-8da35bb821ab");

        migrationBuilder.DeleteData(
            table: "AspNetRoles",
            keyColumn: "Id",
            keyValue: "95f2fa88-03b8-41dd-be92-d2076f1e0052");

        migrationBuilder.DeleteData(
            table: "AspNetRoles",
            keyColumn: "Id",
            keyValue: "ac5879ee-e874-448d-8625-1050852a7da9");
    }
}
