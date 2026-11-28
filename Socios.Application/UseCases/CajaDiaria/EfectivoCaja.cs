using Socios.Application.Interfaces;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.CajaDiaria
{
    /// <summary>
    /// Efectivo de una caja según el sistema: saldo inicial + ingresos − egresos de esa caja en
    /// la cuenta EFECTIVO. Es el ÚNICO lugar donde vive la cuenta: la usan el cierre, la
    /// transferencia que sale de efectivo y los movimientos de egreso en efectivo.
    /// </summary>
    public static class EfectivoCaja
    {
        public static async Task<(decimal SaldoInicial, decimal Ingresos, decimal Egresos, decimal Esperado)> CalcularAsync(
            ICajaRepository caja, EstadoCajaDiaria apertura, int idCuentaEfectivo)
        {
            var saldoInicial = apertura.Saldo ?? 0m;
            var (ingresos, egresos) = await caja.ObtenerTotalesPorCuentaAsync(apertura.Id_CajaDiaria, idCuentaEfectivo);

            return (saldoInicial, ingresos, egresos, saldoInicial + ingresos - egresos);
        }
    }
}
