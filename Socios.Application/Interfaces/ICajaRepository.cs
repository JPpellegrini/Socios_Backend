using Socios.Application.DTOs;
using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    public interface ICajaRepository
    {
        /// <summary>Marca el movimiento de caja para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(Caja movimiento);

        /// <summary>
        /// Suma los ingresos y los egresos de una caja diaria (por el Id_CajaDiaria de su
        /// APERTURA) sobre una cuenta. Sirve para calcular el efectivo que el sistema espera
        /// al cerrar. Devuelve 0 en lo que no tenga movimientos.
        /// </summary>
        Task<(decimal Ingresos, decimal Egresos)> ObtenerTotalesPorCuentaAsync(int idCajaDiaria, int idCuenta);

        /// <summary>
        /// Trae los datos para imprimir el comprobante de una transferencia entre cuentas. Acepta
        /// el Id de cualquiera de sus dos movimientos (egreso o ingreso) y devuelve siempre el
        /// mismo comprobante. Null si el movimiento no existe o no es una transferencia. Solo lectura.
        /// </summary>
        Task<ComprobanteTransferenciaDto?> ObtenerComprobanteTransferenciaAsync(int idMovimiento);

        /// <summary>
        /// Datos para el comprobante de un movimiento de la pantalla "Movimiento". Null si no
        /// existe o si su motivo no es uno de <paramref name="motivosPermitidos"/> (las cuotas y
        /// las transferencias tienen su propio comprobante). Solo lectura.
        /// </summary>
        Task<ComprobanteMovimientoDto?> ObtenerComprobanteMovimientoAsync(int idMovimiento, IEnumerable<string> motivosPermitidos);

        /// <summary>
        /// Movimientos de caja para la grilla de consulta, entre dos fechas (ambas inclusive, ya
        /// resueltas; null = sin límite de ese lado) y con los filtros opcionales, del más antiguo
        /// al más reciente. Solo lectura.
        /// </summary>
        Task<List<CajaMovimientoListadoDto>> BuscarMovimientosAsync(
            CajaMovimientoFiltroDto filtro, DateTime? fechaDesde, DateTime? fechaHasta);

        /// <summary>
        /// Trae los datos para imprimir el comprobante de pago de un movimiento de caja que
        /// corresponde al cobro de una cuota. Null si el movimiento no existe o no es el pago
        /// de una cuota. Solo lectura.
        /// </summary>
        Task<ComprobantePagoDto?> ObtenerComprobantePagoAsync(int idMovimiento);
    }
}
