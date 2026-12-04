using Socios.Application.DTOs;

namespace Socios.Application.UseCases.CierresContables
{
    /// <summary>
    /// Punto de entrada de los cierres contables (mensual; el anual queda pendiente).
    /// </summary>
    public interface ICierreContableUseCase
    {
        /// <summary>
        /// Cierra un mes: desde ese momento no se pueden registrar ajustes con fecha de ese mes.
        /// Exige que el mes haya terminado, que no esté cerrado, que el mes anterior esté
        /// cerrado y que no quede ninguna caja abierta desde ese mes.
        /// </summary>
        Task<CierreMensualResultadoDto> CerrarMesAsync(CierreMensualDto dto, int idUsuario);
    }
}
