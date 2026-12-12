using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dentron.Migrations
{
    /// <inheritdoc />
    public partial class CatalogArchivesAndOptionalToothNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "Works",
                type: "BOOLEAN",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "Workers",
                type: "BOOLEAN",
                nullable: false,
                defaultValue: false);

            // AlterColumn провайдера повторно задаёт тип BLOB, что запрещено в Firebird.
            migrationBuilder.Sql("""ALTER TABLE "OrderWorks" ALTER "ToothNumber" DROP NOT NULL""");

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "Doctors",
                type: "BOOLEAN",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "Clients",
                type: "BOOLEAN",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "Works");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "Workers");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "Clients");

            migrationBuilder.Sql("""UPDATE "OrderWorks" SET "ToothNumber" = '' WHERE "ToothNumber" IS NULL""");
            migrationBuilder.Sql("""ALTER TABLE "OrderWorks" ALTER "ToothNumber" SET NOT NULL""");
        }
    }
}
