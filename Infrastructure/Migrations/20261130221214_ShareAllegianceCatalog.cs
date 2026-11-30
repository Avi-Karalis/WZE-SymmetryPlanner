using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ShareAllegianceCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "Allegiance"
                SET "Type" = 0
                WHERE "Type" NOT IN (0, 1);

                WITH ranked AS (
                    SELECT "Id",
                           FIRST_VALUE("Id") OVER (PARTITION BY "Type" ORDER BY "CreatedAt", "Id") AS canonical_id,
                           ROW_NUMBER() OVER (PARTITION BY "Type" ORDER BY "CreatedAt", "Id") AS row_number
                    FROM "Allegiance"
                )
                UPDATE "ForceLists" AS force_list
                SET "AllegianceId" = ranked.canonical_id
                FROM ranked
                WHERE force_list."AllegianceId" = ranked."Id"
                  AND ranked.row_number > 1;

                WITH ranked AS (
                    SELECT "Id",
                           ROW_NUMBER() OVER (PARTITION BY "Type" ORDER BY "CreatedAt", "Id") AS row_number
                    FROM "Allegiance"
                )
                DELETE FROM "Allegiance" AS allegiance
                USING ranked
                WHERE allegiance."Id" = ranked."Id"
                  AND ranked.row_number > 1;

                UPDATE "Allegiance"
                SET "DeletedAt" = NULL
                WHERE "Type" IN (0, 1);

                INSERT INTO "Allegiance" ("Id", "Type", "DeletedAt", "CreatedAt", "UpdatedAt")
                SELECT '00000000-0000-0000-0000-000000000001'::uuid, 0, NULL, NOW(), NULL
                WHERE NOT EXISTS (SELECT 1 FROM "Allegiance" WHERE "Type" = 0);

                INSERT INTO "Allegiance" ("Id", "Type", "DeletedAt", "CreatedAt", "UpdatedAt")
                SELECT '00000000-0000-0000-0000-000000000002'::uuid, 1, NULL, NOW(), NULL
                WHERE NOT EXISTS (SELECT 1 FROM "Allegiance" WHERE "Type" = 1);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Allegiance_Type",
                table: "Allegiance",
                column: "Type",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Allegiance_Type",
                table: "Allegiance");
        }
    }
}
