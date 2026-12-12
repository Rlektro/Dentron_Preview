using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dentron.Migrations
{
    /// <inheritdoc />
    public partial class LabSettingsAndOrderNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LabSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    DefaultOrderStatusId = table.Column<int>(type: "INTEGER", nullable: false),
                    OrderNumberingMode = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabSettings", x => x.Id);
                    table.CheckConstraint("CK_LabSettings_Single", "\"Id\" = 1");
                    table.ForeignKey(
                        name: "FK_LabSettings_OrderStatuses_D~",
                        column: x => x.DefaultOrderStatusId,
                        principalTable: "OrderStatuses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderNumberCounters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    LastNumber = table.Column<long>(type: "BIGINT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderNumberCounters", x => x.Id);
                    table.CheckConstraint("CK_Counter_NonNegative", "\"LastNumber\" >= 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_LabSettings_DefaultOrderSta~",
                table: "LabSettings",
                column: "DefaultOrderStatusId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LabSettings");

            migrationBuilder.DropTable(
                name: "OrderNumberCounters");
        }
    }
}
