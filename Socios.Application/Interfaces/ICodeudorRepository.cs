using Socios.Application.DTOs;
using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    public interface ICodeudorRepository
    {
        /// <summary>Marca la relación socio↔codeudor para ser insertada. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(Codeudor codeudor);

        /// <summary>Marca la relación socio↔codeudor para ser eliminada. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Eliminar(Codeudor codeudor);

        /// <summary>Indica si la entidad avala a algún socio (figura como codeudor).</summary>
        Task<bool> EsCodeudorAsync(int idEntidad);

        /// <summary>Datos del codeudor (persona, contactos y socios que avala), o null si la entidad no existe.</summary>
        Task<CodeudorDetalleDto?> ObtenerDetalleAsync(int idEntidad);

        /// <summary>Codeudores asignados al socio (por el Id de entidad del socio), por apellido y nombre.</summary>
        Task<List<CodeudorAsignadoDto>> ListarPorSocioAsync(int idEntidadSocio);

        /// <summary>Relaciones del socio con sus codeudores, trackeadas por EF (para poder eliminarlas).</summary>
        Task<List<Codeudor>> ObtenerRelacionesPorSocioAsync(int idEntidadSocio);
    }
}
