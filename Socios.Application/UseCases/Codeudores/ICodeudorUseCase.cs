using Socios.Application.DTOs;

namespace Socios.Application.UseCases.Codeudores
{
    public interface ICodeudorUseCase
    {
        Task<int> CrearAsync(CodeudorCrearDto dto);

        /// <summary>Datos del codeudor para el formulario de modificación.</summary>
        Task<CodeudorDetalleDto> ObtenerAsync(int idEntidad);

        /// <summary>Modifica los datos personales del codeudor y reemplaza sus contactos.</summary>
        Task ModificarAsync(CodeudorModificarDto dto);

        /// <summary>Codeudores asignados al socio.</summary>
        Task<List<CodeudorAsignadoDto>> ListarDeSocioAsync(int idSocio);

        /// <summary>Reemplaza los codeudores del socio por los indicados (al menos uno).</summary>
        Task<List<CodeudorAsignadoDto>> ReemplazarDeSocioAsync(int idSocio, CodeudoresSocioModificarDto dto);
    }
}
