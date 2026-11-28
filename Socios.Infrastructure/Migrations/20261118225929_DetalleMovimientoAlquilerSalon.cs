using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Socios.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DetalleMovimientoAlquilerSalon : Migration
    {
        /// <summary>
        /// Agrega el motivo (detalle de movimiento) 9 "ALQUILER SALÓN" (mismo valor que el HasData
        /// de SociosDbContext). Es un motivo y no una prestación porque cualquier entidad puede
        /// alquilar el salón y los motivos no se renombran desde el sistema (las prestaciones sí).
        /// Mismo criterio que DetalleMovimientoPagoEmpleados:
        ///   - Si el Id 9 no existe, lo inserta.
        ///   - Si existe con el mismo nombre, no hace nada.
        ///   - Si existe con OTRO nombre, falla: puede tener movimientos asociados; revisar a mano.
        /// Al final adelanta la secuencia de Id_Detmov para que el próximo alta no choque.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    v_nombre TEXT;
                BEGIN
                    SELECT "NombreDetalleMovimiento" INTO v_nombre
                    FROM detalle_movimientos WHERE "Id_Detmov" = 9;

                    IF v_nombre IS NULL THEN
                        INSERT INTO detalle_movimientos ("Id_Detmov", "NombreDetalleMovimiento")
                        VALUES (9, 'ALQUILER SALÓN');
                    ELSIF v_nombre <> 'ALQUILER SALÓN' THEN
                        RAISE EXCEPTION 'El detalle de movimiento 9 ya existe como "%". Revíselo antes de aplicar la migración DetalleMovimientoAlquilerSalon.', v_nombre;
                    END IF;
                END $$;

                SELECT setval(
                    pg_get_serial_sequence('detalle_movimientos', 'Id_Detmov'),
                    (SELECT MAX("Id_Detmov") FROM detalle_movimientos));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "detalle_movimientos",
                keyColumn: "Id_Detmov",
                keyValue: 9);
        }
    }
}
