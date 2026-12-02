using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Socios.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AuditoriaEdadTope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "auditoria_edad_tope",
                columns: table => new
                {
                    Id_Auditoria = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Id_TipoPlan = table.Column<int>(type: "integer", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Id_Usuario = table.Column<int>(type: "integer", nullable: false),
                    EdadTopeAnterior = table.Column<int>(type: "integer", nullable: false),
                    EdadTopeNueva = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auditoria_edad_tope", x => x.Id_Auditoria);
                    table.ForeignKey(
                        name: "FK_auditoria_edad_tope_tipo_planes_Id_TipoPlan",
                        column: x => x.Id_TipoPlan,
                        principalTable: "tipo_planes",
                        principalColumn: "Id_TipoPlan",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_auditoria_edad_tope_usuarios_Id_Usuario",
                        column: x => x.Id_Usuario,
                        principalTable: "usuarios",
                        principalColumn: "Id_Usuario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_edad_tope_Id_TipoPlan_FechaHora",
                table: "auditoria_edad_tope",
                columns: new[] { "Id_TipoPlan", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_edad_tope_Id_Usuario",
                table: "auditoria_edad_tope",
                column: "Id_Usuario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auditoria_edad_tope");
        }
    }
}
