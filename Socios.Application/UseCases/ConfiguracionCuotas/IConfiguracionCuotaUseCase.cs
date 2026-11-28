using Socios.Application.DTOs;

namespace Socios.Application.UseCases.ConfiguracionCuotas
{
    /// <summary>
    /// Punto de entrada de los casos de uso de la configuración de cuotas.
    /// </summary>
    public interface IConfiguracionCuotaUseCase
    {
        /// <summary>
        /// Modifica el importe de la cuota del concepto SOCIO y actualiza la fecha de
        /// última modificación.
        /// </summary>
        Task ModificarImporteSocioAsync(ConfiguracionCuotaModificarDto dto);

        /// <summary>
        /// Modifica la cuota de SEPELIO "hasta el tope": importe + tope de edad (en el plan
        /// asociado). Actualiza la fecha de última modificación.
        /// </summary>
        Task ModificarSepelioHastaAsync(SepelioHastaModificarDto dto);

        /// <summary>
        /// Modifica la cuota de SEPELIO "más de" (sin tope propio): solo el importe.
        /// Actualiza la fecha de última modificación.
        /// </summary>
        Task ModificarSepelioMasDeAsync(SepelioMasDeModificarDto dto);

        /// <summary>
        /// Simula, sin guardar, el cambio de la cuota de SEPELIO "hasta el tope" (importe y tope):
        /// socios que cambian de tramo y recaudación mensual estimada antes y después.
        /// </summary>
        Task<SimulacionSepelioDto> SimularSepelioHastaAsync(SepelioHastaModificarDto dto);

        /// <summary>
        /// Simula, sin guardar, el cambio de importe de la cuota de SEPELIO "más de":
        /// recaudación mensual estimada antes y después.
        /// </summary>
        Task<SimulacionSepelioDto> SimularSepelioMasDeAsync(SepelioMasDeModificarDto dto);
    }
}
