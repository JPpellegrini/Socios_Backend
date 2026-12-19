using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Socios.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SocioReingresos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "socio_reingresos",
                columns: table => new
                {
                    Id_Reingreso = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Id_Entidad = table.Column<int>(type: "integer", nullable: false),
                    Id_Baja = table.Column<int>(type: "integer", nullable: false),
                    Fecha_Reingreso = table.Column<DateTime>(type: "date", nullable: false),
                    Modalidad = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Id_Usuario = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_socio_reingresos", x => x.Id_Reingreso);
                    table.ForeignKey(
                        name: "FK_socio_reingresos_entidad_bajas_Id_Baja",
                        column: x => x.Id_Baja,
                        principalTable: "entidad_bajas",
                        principalColumn: "Id_Baja",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_socio_reingresos_entidades_Id_Entidad",
                        column: x => x.Id_Entidad,
                        principalTable: "entidades",
                        principalColumn: "Id_Entidad",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_socio_reingresos_usuarios_Id_Usuario",
                        column: x => x.Id_Usuario,
                        principalTable: "usuarios",
                        principalColumn: "Id_Usuario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_socio_reingresos_Id_Baja",
                table: "socio_reingresos",
                column: "Id_Baja");

            migrationBuilder.CreateIndex(
                name: "IX_socio_reingresos_Id_Entidad",
                table: "socio_reingresos",
                column: "Id_Entidad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_socio_reingresos_Id_Usuario",
                table: "socio_reingresos",
                column: "Id_Usuario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "socio_reingresos");
        }
    }
}
