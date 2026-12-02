using Socios.Application.DTOs;
using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    /// <summary>Registros de auditoría de los cambios del tope de edad de los planes de sepelio.</summary>
    public interface IAuditoriaEdadTopeRepository
    {
        /// <summary>Marca el registro para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(AuditoriaEdadTope auditoria);

        /// <summary>Cambios registrados, del más reciente al más antiguo, con los filtros indicados. Solo lectura.</summary>
        Task<List<AuditoriaEdadTopeDto>> ListarAsync(AuditoriaEdadTopeFiltroDto filtro);
    }
}
