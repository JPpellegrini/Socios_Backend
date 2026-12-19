using Socios.Domain.Entities;
using Socios.Application.DTOs;

namespace Socios.Application.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<Usuario?> GetByUsuarioNombreAsync(string usuarioNombre);
        Task<List<UsuarioListadoDto>> BuscarUsuarioAsync(UsuarioFiltroDto filtro);
        Task<Usuario> CrearUsuarioAsync(UsuarioCrearDto dto);
        Task<Usuario?> DarDeBajaUsuarioAsync(int idUsuario);
        Task<Usuario?> ModificarUsuarioAsync(int idUsuario, UsuarioModificarDto dto);

        /// <summary>
        /// Usuarios para el filtro de las auditorías de cuotas: los que tienen el rol indicado más
        /// los que figuran en alguna auditoría (activos e inactivos), ordenados por nombre.
        /// </summary>
        Task<List<UsuarioOpcionDto>> ListarParaAuditoriaCuotasAsync(string rolNombre);

        /// <summary>Nombre del usuario, o null si no existe.</summary>
        Task<string?> ObtenerNombreAsync(int idUsuario);
    }
}
