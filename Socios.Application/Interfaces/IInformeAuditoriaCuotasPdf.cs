using Socios.Application.DTOs;

namespace Socios.Application.Interfaces
{
    /// <summary>
    /// Arma los PDF de las auditorías de la configuración de cuotas (cambios del tope de edad y
    /// cambios de importe). La implementación (librería de PDF, diseño de la hoja) vive en Infraestructura.
    /// </summary>
    public interface IInformeAuditoriaCuotasPdf
    {
        /// <param name="usuario">Nombre del usuario filtrado, para mostrarlo en los filtros; null = todos.</param>
        byte[] GenerarEdadTope(List<AuditoriaEdadTopeDto> registros, AuditoriaEdadTopeFiltroDto filtro, string? usuario);

        /// <param name="usuario">Nombre del usuario filtrado, para mostrarlo en los filtros; null = todos.</param>
        byte[] GenerarImporteCuota(List<AuditoriaImporteCuotaDto> registros, AuditoriaImporteCuotaFiltroDto filtro, string? usuario);
    }
}
