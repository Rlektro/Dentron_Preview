using System;
using FirebirdSql.EntityFrameworkCore.Firebird.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dentron.Migrations
{
    /// <inheritdoc />
    public partial class WarehouseMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Materials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Fb:ValueGenerationStrategy", FbValueGenerationStrategy.IdentityColumn),
                    Name = table.Column<string>(type: "VARCHAR(120)", maxLength: 120, nullable: false),
                    Unit = table.Column<string>(type: "VARCHAR(20)", maxLength: 20, nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Materials", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MaterialMovements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Fb:ValueGenerationStrategy", FbValueGenerationStrategy.IdentityColumn),
                    MaterialId = table.Column<int>(type: "INTEGER", nullable: false),
                    MovementDate = table.Column<DateOnly>(type: "DATE", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,3)", precision: 18, scale: 3, nullable: false),
                    Price = table.Column<decimal>(type: "DECIMAL(18,2)", precision: 18, scale: 2, nullable: true),
                    Supplier = table.Column<string>(type: "VARCHAR(120)", maxLength: 120, nullable: true),
                    Invoice = table.Column<string>(type: "VARCHAR(60)", maxLength: 60, nullable: true),
                    Reason = table.Column<string>(type: "VARCHAR(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaterialMovements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaterialMovements_Materials~",
                        column: x => x.MaterialId,
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MaterialAllocations",
                columns: table => new
                {
                    IssueId = table.Column<int>(type: "INTEGER", nullable: false),
                    ReceiptId = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<decimal>(type: "DECIMAL(18,3)", precision: 18, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaterialAllocations", x => new { x.IssueId, x.ReceiptId });
                    table.ForeignKey(
                        name: "FK_MaterialAllocations_Materia~",
                        column: x => x.IssueId,
                        principalTable: "MaterialMovements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaterialAllocations_Materi~1",
                        column: x => x.ReceiptId,
                        principalTable: "MaterialMovements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaterialAllocations_Receipt~",
                table: "MaterialAllocations",
                column: "ReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_MaterialMovements_MaterialId",
                table: "MaterialMovements",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_Materials_Name_Unit",
                table: "Materials",
                columns: new[] { "Name", "Unit" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaterialAllocations");

            migrationBuilder.DropTable(
                name: "MaterialMovements");

            migrationBuilder.DropTable(
                name: "Materials");
        }
    }
}
