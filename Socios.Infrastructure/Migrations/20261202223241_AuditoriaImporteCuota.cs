using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Socios.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AuditoriaImporteCuota : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "auditoria_importe_cuota",
                columns: table => new
                {
                    Id_Auditoria = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Id_TipoCuota = table.Column<int>(type: "integer", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Id_Usuario = table.Column<int>(type: "integer", nullable: false),
                    ImporteAnterior = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ImporteNuevo = table.Column<decimal>(type: "numeric(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auditoria_importe_cuota", x => x.Id_Auditoria);
                    table.ForeignKey(
                        name: "FK_auditoria_importe_cuota_tipo_cuotas_Id_TipoCuota",
                        column: x => x.Id_TipoCuota,
                        principalTable: "tipo_cuotas",
                        principalColumn: "Id_TipoCuota",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_auditoria_importe_cuota_usuarios_Id_Usuario",
                        column: x => x.Id_Usuario,
                        principalTable: "usuarios",
                        principalColumn: "Id_Usuario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_importe_cuota_Id_TipoCuota_FechaHora",
                table: "auditoria_importe_cuota",
                columns: new[] { "Id_TipoCuota", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_importe_cuota_Id_Usuario",
                table: "auditoria_importe_cuota",
                column: "Id_Usuario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auditoria_importe_cuota");
        }
    }
}
