using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Socios.Application.DTOs;

namespace Socios.Infrastructure.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly SociosDbContext _context;

        public UsuarioRepository(SociosDbContext context)
        {
            _context = context;
        }

        public async Task<Usuario?> GetByUsuarioNombreAsync(string usuarioNombre)
        {
            return await _context.Usuarios
                .Include(u => u.Rol)
                .FirstOrDefaultAsync(x => x.UsuarioNombre == usuarioNombre);
        }

        public async Task<List<UsuarioListadoDto>> BuscarUsuarioAsync(UsuarioFiltroDto filtro)
        {
            var query =
                from u in _context.Usuarios
                join r in _context.Roles on u.Id_Rol equals r.Id_Rol
                where (string.IsNullOrEmpty(filtro.Usuario)
                       || u.UsuarioNombre.ToLower().Contains(filtro.Usuario.Trim().ToLower()))
                   && (string.IsNullOrEmpty(filtro.Rol)
                       || r.RolNombre.ToLower().Contains(filtro.Rol.Trim().ToLower()))
                select new UsuarioListadoDto
                {
                    Id_Usuario = u.Id_Usuario,
                    UsuarioNombre = u.UsuarioNombre,
                    Estado = u.Estado,
                    RolNombre = r.RolNombre,
                    Descripcion = r.Descripcion
                };

            return await query.ToListAsync();
        }

        public async Task<List<UsuarioOpcionDto>> ListarParaAuditoriaCuotasAsync(string rolNombre)
        {
            // Además del rol, se incluye a quien figure en alguna de las dos auditorías: así un usuario
            // que hizo cambios y después cambió de rol sigue pudiendo elegirse en el filtro.
            return await (
                from u in _context.Usuarios.AsNoTracking()
                join r in _context.Roles on u.Id_Rol equals r.Id_Rol
                where r.RolNombre == rolNombre
                   || _context.AuditoriasEdadTope.Any(a => a.Id_Usuario == u.Id_Usuario)
                   || _context.AuditoriasImporteCuota.Any(a => a.Id_Usuario == u.Id_Usuario)
                orderby u.UsuarioNombre
                select new UsuarioOpcionDto
                {
                    IdUsuario = u.Id_Usuario,
                    Usuario = u.UsuarioNombre,
                    Estado = u.Estado
                })
                .ToListAsync();
        }

        public async Task<string?> ObtenerNombreAsync(int idUsuario)
        {
            return await _context.Usuarios.AsNoTracking()
                .Where(u => u.Id_Usuario == idUsuario)
                .Select(u => u.UsuarioNombre)
                .FirstOrDefaultAsync();
        }

        public async Task<Usuario?> ObtenerPorIdAsync(int idUsuario)
        {
            return await _context.Usuarios
                .Include(u => u.Rol)
                .FirstOrDefaultAsync(u => u.Id_Usuario == idUsuario);
        }

        public async Task<bool> ExisteNombreAsync(string usuarioNombre, int? excluirIdUsuario = null)
        {
            var nombre = usuarioNombre.Trim().ToUpper();
            return await _context.Usuarios.AnyAsync(u =>
                u.UsuarioNombre.Trim().ToUpper() == nombre &&
                (excluirIdUsuario == null || u.Id_Usuario != excluirIdUsuario));
        }

        public async Task<Rol?> ObtenerRolAsync(int idRol)
        {
            return await _context.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id_Rol == idRol);
        }

        public async Task<int> ContarActivosConRolAsync(string rolNombre, int? excluirIdUsuario = null)
        {
            return await _context.Usuarios.CountAsync(u =>
                u.Estado.Trim().ToUpper() == "ACTIVO" &&
                u.Rol.RolNombre == rolNombre &&
                (excluirIdUsuario == null || u.Id_Usuario != excluirIdUsuario));
        }

        public void Agregar(Usuario usuario) => _context.Usuarios.Add(usuario);
    }
}
