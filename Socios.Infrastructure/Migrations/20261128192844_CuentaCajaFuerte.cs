using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Socios.Infrastructure.Migrations
{
    /// <summary>
    /// Crea la cuenta "CAJA FUERTE": el efectivo guardado del Centro, separado de la caja de las
    /// cajeras (cuenta EFECTIVO, que el cierre controla por número de caja). Lo que entra o sale
    /// de la caja fuerte NO afecta el cierre de ninguna cajera.
    ///
    /// Se inserta con SQL y no con HasData para que el Id lo asigne la secuencia (en algunas
    /// bases la secuencia de cuentas ya avanzó). El código la ubica por su nombre exacto, igual
    /// que EFECTIVO (las cuentas no se renombran desde el sistema). Si ya existe, no hace nada.
    /// El saldo inicial queda en 0: hay que contar la caja fuerte y cargarlo una vez.
    /// </summary>
    public partial class CuentaCajaFuerte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO cuentas ("NombreCuenta", "NroCuenta", "Estado", "SaldoInicial")
                SELECT 'CAJA FUERTE', 0, 'ACTIVA', 0
                WHERE NOT EXISTS (SELECT 1 FROM cuentas WHERE "NombreCuenta" = 'CAJA FUERTE');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Solo si ningún movimiento la usa: con movimientos registrados no se puede quitar.
            migrationBuilder.Sql("""
                DELETE FROM cuentas cu
                WHERE cu."NombreCuenta" = 'CAJA FUERTE'
                  AND NOT EXISTS (SELECT 1 FROM caja c WHERE c."Id_Cuenta" = cu."Id_Cuenta");
                """);
        }
    }
}
