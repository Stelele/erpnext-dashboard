using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedLivestockFeatureAndRecipe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Features",
                columns: new[] { "Id", "Code", "CreatedOn", "Description", "IsDeleted", "Name", "UpdatedOn" },
                values: new object[] { "00000000-0000-0000-0002-000000000005", "livestock", new DateTimeOffset(new DateTime(2026, 6, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Analytics pages for the Frappe livestock app", false, "Livestock", new DateTimeOffset(new DateTime(2026, 6, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.InsertData(
                table: "Recipes",
                columns: new[] { "Id", "CreatedOn", "Description", "IsDeleted", "Name", "UpdatedOn" },
                values: new object[] { "00000000-0000-0000-0002-000000000103", new DateTimeOffset(new DateTime(2026, 6, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Analytics pages for the Frappe livestock app", false, "Livestock", new DateTimeOffset(new DateTime(2026, 6, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            migrationBuilder.InsertData(
                table: "RecipeFeatures",
                columns: new[] { "Id", "CreatedOn", "FeatureId", "RecipeId", "UpdatedOn" },
                values: new object[] { "00000000-0000-0000-0002-000000000206", new DateTimeOffset(new DateTime(2026, 6, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "00000000-0000-0000-0002-000000000005", "00000000-0000-0000-0002-000000000103", new DateTimeOffset(new DateTime(2026, 6, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RecipeFeatures",
                keyColumn: "Id",
                keyValue: "00000000-0000-0000-0002-000000000206");

            migrationBuilder.DeleteData(
                table: "Features",
                keyColumn: "Id",
                keyValue: "00000000-0000-0000-0002-000000000005");

            migrationBuilder.DeleteData(
                table: "Recipes",
                keyColumn: "Id",
                keyValue: "00000000-0000-0000-0002-000000000103");
        }
    }
}
