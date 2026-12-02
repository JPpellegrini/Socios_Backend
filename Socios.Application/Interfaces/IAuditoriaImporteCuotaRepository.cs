using Socios.Application.DTOs;
using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    /// <summary>Registros de auditoría de los cambios de importe de los tipos de cuota.</summary>
    public interface IAuditoriaImporteCuotaRepository
    {
        /// <summary>Marca el registro para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(AuditoriaImporteCuota auditoria);

        /// <summary>Cambios registrados, del más reciente al más antiguo, con los filtros indicados. Solo lectura.</summary>
        Task<List<AuditoriaImporteCuotaDto>> ListarAsync(AuditoriaImporteCuotaFiltroDto filtro);
    }
}
