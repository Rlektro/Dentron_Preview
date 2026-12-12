using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dentron.Migrations
{
    /// <inheritdoc />
    public partial class OrderStatusSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "OrderStatuses",
                type: "BOOLEAN",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SystemCode",
                table: "OrderStatuses",
                type: "VARCHAR(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrderStatuses_SystemCode",
                table: "OrderStatuses",
                column: "SystemCode",
                unique: true);

            migrationBuilder.Sql("""
                CREATE EXCEPTION DENTRON_SYSTEM_STATUS 'Protected system order status'
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER DENTRON_PROTECT_STATUS FOR "OrderStatuses"
                ACTIVE BEFORE UPDATE OR DELETE POSITION 0
                AS
                BEGIN
                    IF (OLD."SystemCode" IS NOT NULL) THEN
                    BEGIN
                        IF (DELETING OR NEW."IsArchived" OR
                            NEW."SystemCode" IS DISTINCT FROM OLD."SystemCode") THEN
                            EXCEPTION DENTRON_SYSTEM_STATUS;
                    END
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER DENTRON_PROTECT_STATUS");
            migrationBuilder.Sql("DROP EXCEPTION DENTRON_SYSTEM_STATUS");

            migrationBuilder.DropIndex(
                name: "IX_OrderStatuses_SystemCode",
                table: "OrderStatuses");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "OrderStatuses");

            migrationBuilder.DropColumn(
                name: "SystemCode",
                table: "OrderStatuses");
        }
    }
}
