using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.Pagos
{
    /// <summary>
    /// Cuenta donde entra o sale el dinero según el método de pago. Es el ÚNICO lugar donde vive
    /// la regla (la usan el cobro de cuotas y los movimientos de caja). Hay dos cuentas de
    /// efectivo:
    ///   - EFECTIVO: la caja de las cajeras (el cierre la controla por número de caja).
    ///   - CAJA FUERTE: el efectivo guardado del Centro (no afecta el cierre de nadie).
    /// Reglas:
    ///   - Método EFECTIVO: sin cuenta → EFECTIVO. Se acepta CAJA FUERTE solo donde se permite
    ///     (pantalla Movimiento); el cobro de cuotas entra siempre a la caja de la cajera.
    ///   - Otro método (ej. transferencia): la cuenta es obligatoria, tiene que existir, estar
    ///     ACTIVA y no ser una cuenta de efectivo.
    /// </summary>
    public static class CuentaSegunMetodoPago
    {
        public const string Efectivo = "EFECTIVO";
        public const string CajaFuerte = "CAJA FUERTE";
        private const string CuentaActiva = "ACTIVA";

        /// <summary>Indica si la cuenta es de efectivo (caja de las cajeras o caja fuerte).</summary>
        public static bool EsCuentaDeEfectivo(Cuenta cuenta) =>
            cuenta.NombreCuenta is Efectivo or CajaFuerte;

        public static async Task<Cuenta> ResolverAsync(
            ICuentaRepository cuentas, MetodoPago metodoPago, int? idCuenta, bool admiteCajaFuerte = false)
        {
            var cuentaEfectivo = await cuentas.ObtenerPorNombreAsync(Efectivo)
                ?? throw new ReglaNegocioException("No está configurada la cuenta EFECTIVO.");

            if (metodoPago.NombreMetodoPago == Efectivo)
            {
                if (!idCuenta.HasValue || idCuenta.Value == cuentaEfectivo.Id_Cuenta)
                    return cuentaEfectivo;

                if (admiteCajaFuerte)
                {
                    var cajaFuerte = await cuentas.ObtenerPorNombreAsync(CajaFuerte);
                    if (cajaFuerte is not null && idCuenta.Value == cajaFuerte.Id_Cuenta)
                    {
                        if (cajaFuerte.Estado != CuentaActiva)
                            throw new ReglaNegocioException("La CAJA FUERTE no está activa.");
                        return cajaFuerte;
                    }

                    throw new ReglaNegocioException("Con pago en efectivo la cuenta debe ser EFECTIVO o CAJA FUERTE.");
                }

                throw new ReglaNegocioException("Con pago en efectivo la cuenta debe ser EFECTIVO.");
            }

            if (!idCuenta.HasValue)
                throw new ReglaNegocioException($"Debe indicar la cuenta para el pago con {metodoPago.NombreMetodoPago}.");

            var cuenta = await cuentas.ObtenerPorIdAsync(idCuenta.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró la cuenta indicada.");

            if (EsCuentaDeEfectivo(cuenta))
                throw new ReglaNegocioException($"La cuenta {cuenta.NombreCuenta} es de efectivo: no corresponde a un pago con {metodoPago.NombreMetodoPago}.");

            if (cuenta.Estado != CuentaActiva)
                throw new ReglaNegocioException($"La cuenta {cuenta.NombreCuenta} no está activa.");

            return cuenta;
        }
    }
}
