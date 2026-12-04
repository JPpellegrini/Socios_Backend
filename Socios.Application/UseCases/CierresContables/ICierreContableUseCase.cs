using Socios.Application.DTOs;

namespace Socios.Application.UseCases.CierresContables
{
    /// <summary>
    /// Punto de entrada de los cierres contables: mensual y anual (cierre de ejercicio).
    /// </summary>
    public interface ICierreContableUseCase
    {
        /// <summary>
        /// Cierra un mes: desde ese momento no se pueden registrar ajustes con fecha de ese mes.
        /// Exige que el mes haya terminado, que no esté cerrado, que el mes anterior esté
        /// cerrado, que no quede ninguna caja abierta desde ese mes y, para enero, que el año
        /// anterior tenga su cierre anual (si ese año se usó).
        /// </summary>
        Task<CierreMensualResultadoDto> CerrarMesAsync(CierreMensualDto dto, int idUsuario);

        /// <summary>
        /// Cierra el ejercicio (año calendario). Exige que el año haya terminado, que no esté
        /// cerrado, que el año anterior esté cerrado (si hay algún cierre anual) y que diciembre
        /// de ese año esté cerrado.
        /// </summary>
        Task<CierreAnualResultadoDto> CerrarEjercicioAsync(CierreAnualDto dto, int idUsuario);
    }
}
