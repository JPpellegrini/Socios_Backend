using Socios.Domain.Entities;
using Socios.Application.DTOs;

namespace Socios.Application.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<Usuario?> GetByUsuarioNombreAsync(string usuarioNombre);
        Task<List<UsuarioListadoDto>> BuscarUsuarioAsync(UsuarioFiltroDto filtro);

        /// <summary>Usuario con su rol, trackeado para modificarlo. Null si no existe.</summary>
        Task<Usuario?> ObtenerPorIdAsync(int idUsuario);

        /// <summary>Indica si ya hay otro usuario con ese nombre (sin distinguir mayúsculas).</summary>
        Task<bool> ExisteNombreAsync(string usuarioNombre, int? excluirIdUsuario = null);

        /// <summary>Rol por Id, o null si no existe.</summary>
        Task<Rol?> ObtenerRolAsync(int idRol);

        /// <summary>
        /// Cantidad de usuarios ACTIVOS con el rol indicado, sin contar al usuario excluido.
        /// </summary>
        Task<int> ContarActivosConRolAsync(string rolNombre, int? excluirIdUsuario = null);

        /// <summary>Marca el usuario para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(Usuario usuario);

        /// <summary>
        /// Usuarios para el filtro de las auditorías de cuotas: los que tienen el rol indicado más
        /// los que figuran en alguna auditoría (activos e inactivos), ordenados por nombre.
        /// </summary>
        Task<List<UsuarioOpcionDto>> ListarParaAuditoriaCuotasAsync(string rolNombre);

        /// <summary>Nombre del usuario, o null si no existe.</summary>
        Task<string?> ObtenerNombreAsync(int idUsuario);
    }
}
