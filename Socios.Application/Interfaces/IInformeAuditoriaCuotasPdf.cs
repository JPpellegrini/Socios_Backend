using Socios.Application.DTOs;

namespace Socios.Application.Interfaces
{
    /// <summary>
    /// Arma los PDF de las auditorías de la configuración de cuotas (cambios del tope de edad y
    /// cambios de importe). La implementación (librería de PDF, diseño de la hoja) vive en Infraestructura.
    /// </summary>
    public interface IInformeAuditoriaCuotasPdf
    {
        byte[] GenerarEdadTope(List<AuditoriaEdadTopeDto> registros, AuditoriaEdadTopeFiltroDto filtro);

        byte[] GenerarImporteCuota(List<AuditoriaImporteCuotaDto> registros, AuditoriaImporteCuotaFiltroDto filtro);
    }
}
