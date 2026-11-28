using Socios.Application.DTOs;

namespace Socios.Application.UseCases.CajaDiaria
{
    /// <summary>
    /// Casos de uso de la pantalla "Movimiento": ingresos y egresos que no son cobro de cuotas
    /// ni transferencias entre cuentas.
    /// </summary>
    public interface IMovimientoCajaUseCase
    {
        /// <summary>Motivos de la pantalla, con lo que exige cada uno.</summary>
        Task<List<MotivoMovimientoDto>> ListarMotivosAsync();

        /// <summary>Registra el movimiento en la caja abierta del usuario.</summary>
        Task<MovimientoCajaResultadoDto> RegistrarAsync(MovimientoCajaCrearDto dto, int idUsuario);

        /// <summary>Genera (o reimprime) el PDF del comprobante de un movimiento de esta pantalla.</summary>
        Task<byte[]> GenerarComprobanteAsync(int idMovimiento);
    }
}
