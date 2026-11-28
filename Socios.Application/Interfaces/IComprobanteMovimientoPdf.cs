using Socios.Application.DTOs;

namespace Socios.Application.Interfaces
{
    /// <summary>
    /// Arma el PDF del comprobante de un movimiento de la pantalla "Movimiento" (colaboración,
    /// alquiler, pago a proveedor o empleado, ajuste). La implementación vive en Infraestructura.
    /// </summary>
    public interface IComprobanteMovimientoPdf
    {
        /// <summary>Genera el PDF del comprobante y devuelve el contenido del archivo.</summary>
        byte[] Generar(ComprobanteMovimientoDto comprobante);
    }
}
