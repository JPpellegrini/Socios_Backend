using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Socios.Infrastructure.Migrations
{
    /// <summary>
    /// Prestaciones: el tipo pasa a ser COLABORACION o SERVICIO (antes COLABORACION o PRESTACION).
    ///   - COLABORACION: lo que aporta un colaborador al Centro. Solo se asigna a colaboradores.
    ///   - SERVICIO: lo que el Centro le paga a un proveedor. Solo se asigna a proveedores.
    /// Además:
    ///   - Corrige los seeds (CARDIOLOGÍA estaba asignada a la vez a un colaborador y a un
    ///     proveedor): PODOLOGÍA y CARDIOLOGÍA → COLABORACION; COMISIÓN COBRADOR → SERVICIO;
    ///     ALQUILER SALÓN → SERVICIO e INACTIVA (ahora es motivo de caja); nuevos servicios
    ///     INSUMOS MÉDICOS (1001) y MANTENIMIENTO (1002); proveedores 1001/1002 → INSUMOS MÉDICOS,
    ///     1003 → MANTENIMIENTO.
    ///   - Toda otra prestación que siga como PRESTACION pasa a SERVICIO.
    ///   - Quita el valor por defecto 'PRESTACION' de la columna (violaría la restricción nueva).
    ///   - Índice único por entidad en colaboradores y proveedores: una sola ficha (y una sola
    ///     prestación) por entidad.
    ///   - Si después de todo esto queda un colaborador con un SERVICIO o un proveedor con una
    ///     COLABORACION, la migración FALLA con el detalle: hay que corregir esos datos a mano
    ///     (no se adivina a qué prestación pasarlos).
    /// </summary>
    public partial class PrestacionTipoServicio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_prestaciones_Tipo",
                table: "prestaciones");

            migrationBuilder.DropIndex(
                name: "IX_colaboradores_Id_Entidad",
                table: "colaboradores");

            migrationBuilder.DropIndex(
                name: "IX_proveedores_Id_Entidad",
                table: "proveedores");

            migrationBuilder.Sql("""ALTER TABLE prestaciones ALTER COLUMN "Tipo" DROP DEFAULT;""");

            // Seeds.
            migrationBuilder.UpdateData(
                table: "prestaciones", keyColumn: "Id_Prestacion", keyValue: 1,
                column: "Tipo", value: "COLABORACION");

            migrationBuilder.UpdateData(
                table: "prestaciones", keyColumn: "Id_Prestacion", keyValue: 2,
                column: "Tipo", value: "COLABORACION");

            migrationBuilder.UpdateData(
                table: "prestaciones", keyColumn: "Id_Prestacion", keyValue: 3,
                columns: new[] { "Estado", "Tipo" }, values: new object[] { "INACTIVA", "SERVICIO" });

            migrationBuilder.UpdateData(
                table: "prestaciones", keyColumn: "Id_Prestacion", keyValue: 4,
                column: "Tipo", value: "SERVICIO");

            migrationBuilder.InsertData(
                table: "prestaciones",
                columns: new[] { "Id_Prestacion", "Estado", "NombrePrestacion", "Tipo" },
                values: new object[,]
                {
                    { 1001, "ACTIVA", "INSUMOS MÉDICOS", "SERVICIO" },
                    { 1002, "ACTIVA", "MANTENIMIENTO", "SERVICIO" }
                });

            migrationBuilder.UpdateData(
                table: "proveedores", keyColumn: "Id_Proveedor", keyValue: 1001,
                column: "Id_Prestacion", value: 1001);

            migrationBuilder.UpdateData(
                table: "proveedores", keyColumn: "Id_Proveedor", keyValue: 1002,
                column: "Id_Prestacion", value: 1001);

            migrationBuilder.UpdateData(
                table: "proveedores", keyColumn: "Id_Proveedor", keyValue: 1003,
                column: "Id_Prestacion", value: 1002);

            // El resto de las prestaciones (cargadas por los usuarios) que sigan como PRESTACION.
            migrationBuilder.Sql("""UPDATE prestaciones SET "Tipo" = 'SERVICIO' WHERE "Tipo" = 'PRESTACION';""");

            // Control: nadie puede quedar con una prestación del tipo equivocado.
            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    v_detalle TEXT;
                BEGIN
                    SELECT string_agg(x.detalle, '; ') INTO v_detalle
                    FROM (
                        SELECT 'colaborador entidad ' || c."Id_Entidad" || ' con ' || p."NombrePrestacion" || ' (SERVICIO)' AS detalle
                        FROM colaboradores c JOIN prestaciones p ON p."Id_Prestacion" = c."Id_Prestacion"
                        WHERE p."Tipo" <> 'COLABORACION'
                        UNION ALL
                        SELECT 'proveedor entidad ' || v."Id_Entidad" || ' con ' || p."NombrePrestacion" || ' (COLABORACION)'
                        FROM proveedores v JOIN prestaciones p ON p."Id_Prestacion" = v."Id_Prestacion"
                        WHERE p."Tipo" <> 'SERVICIO'
                    ) x;

                    IF v_detalle IS NOT NULL THEN
                        RAISE EXCEPTION 'Prestaciones con tipo incorrecto: %. Corríjalas antes de aplicar la migración PrestacionTipoServicio.', v_detalle;
                    END IF;
                END $$;
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_prestaciones_Tipo",
                table: "prestaciones",
                sql: "\"Tipo\" IN ('COLABORACION', 'SERVICIO')");

            migrationBuilder.CreateIndex(
                name: "IX_colaboradores_Id_Entidad",
                table: "colaboradores",
                column: "Id_Entidad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_proveedores_Id_Entidad",
                table: "proveedores",
                column: "Id_Entidad",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_prestaciones_Tipo",
                table: "prestaciones");

            migrationBuilder.DropIndex(
                name: "IX_colaboradores_Id_Entidad",
                table: "colaboradores");

            migrationBuilder.DropIndex(
                name: "IX_proveedores_Id_Entidad",
                table: "proveedores");

            // Primero los proveedores vuelven a su prestación anterior; recién después se pueden
            // borrar las prestaciones nuevas.
            migrationBuilder.UpdateData(
                table: "proveedores", keyColumn: "Id_Proveedor", keyValue: 1001,
                column: "Id_Prestacion", value: 1);

            migrationBuilder.UpdateData(
                table: "proveedores", keyColumn: "Id_Proveedor", keyValue: 1002,
                column: "Id_Prestacion", value: 2);

            migrationBuilder.UpdateData(
                table: "proveedores", keyColumn: "Id_Proveedor", keyValue: 1003,
                column: "Id_Prestacion", value: 3);

            migrationBuilder.DeleteData(
                table: "prestaciones", keyColumn: "Id_Prestacion", keyValue: 1001);

            migrationBuilder.DeleteData(
                table: "prestaciones", keyColumn: "Id_Prestacion", keyValue: 1002);

            migrationBuilder.UpdateData(
                table: "prestaciones", keyColumn: "Id_Prestacion", keyValue: 3,
                column: "Estado", value: "ACTIVA");

            migrationBuilder.Sql("""UPDATE prestaciones SET "Tipo" = 'PRESTACION' WHERE "Tipo" = 'SERVICIO' OR "Id_Prestacion" IN (1, 2);""");

            migrationBuilder.Sql("""ALTER TABLE prestaciones ALTER COLUMN "Tipo" SET DEFAULT 'PRESTACION';""");

            migrationBuilder.AddCheckConstraint(
                name: "CK_prestaciones_Tipo",
                table: "prestaciones",
                sql: "\"Tipo\" IN ('COLABORACION', 'PRESTACION')");

            migrationBuilder.CreateIndex(
                name: "IX_colaboradores_Id_Entidad",
                table: "colaboradores",
                column: "Id_Entidad");

            migrationBuilder.CreateIndex(
                name: "IX_proveedores_Id_Entidad",
                table: "proveedores",
                column: "Id_Entidad");
        }
    }
}
