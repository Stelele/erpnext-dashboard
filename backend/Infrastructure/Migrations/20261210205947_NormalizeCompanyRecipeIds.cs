using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeCompanyRecipeIds : Migration
    {
        // The rollout backfills (AddDefaultRecipeAssignments,
        // BackfillRefundRecipeAssignments) wrote Id as 32 undashed hex chars.
        // EF reads those but deletes/updates by the dashed lowercase form, so
        // such rows could never be removed (0 rows affected → 500). Rewrite
        // them into the 8-4-4-4-12 form EF writes.
        public const string NormalizeSql = """
            UPDATE "CompanyRecipes"
            SET "Id" = lower(
                substr("Id", 1, 8) || '-' || substr("Id", 9, 4) || '-' ||
                substr("Id", 13, 4) || '-' || substr("Id", 17, 4) || '-' ||
                substr("Id", 21, 12))
            WHERE length("Id") = 32 AND instr("Id", '-') = 0;
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(NormalizeSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nothing to undo: the dashed form is the canonical one.
        }
    }
}
