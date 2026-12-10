using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BackfillRefundRecipeAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // One-time rollout seeding: every company present at migration
            // time also gets the seeded "Refund" recipe, so existing companies
            // keep the refund pages they had before feature gating shipped.
            // Lives here rather than in AddDefaultRecipeAssignments because the
            // Refund recipe is only inserted by SeedRefundAndRenameExpenses.
            // INSERT OR IGNORE skips companies that already hold it; the fixed
            // CreatedOn marks the backfilled rows so Down removes only those.
            migrationBuilder.Sql("""
                INSERT OR IGNORE INTO "CompanyRecipes" ("Id","CompanyId","RecipeId","CreatedOn","UpdatedOn")
                SELECT lower(hex(randomblob(16))), c."Id", '00000000-0000-0000-0002-000000000101', '2026-12-10T00:00:00+00:00', '2026-12-10T00:00:00+00:00' FROM "Companies" c;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "CompanyRecipes"
                WHERE "RecipeId" = '00000000-0000-0000-0002-000000000101'
                  AND "CreatedOn" = '2026-12-10T00:00:00+00:00';
                """);
        }
    }
}
