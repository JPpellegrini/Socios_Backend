using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.Usuarios
{
    /// <summary>
    /// Alta, baja y modificación de usuarios del sistema. Reglas:
    ///   - El nombre de usuario es único (sin distinguir mayúsculas) → 409.
    ///   - El rol debe existir → 404.
    ///   - Siempre tiene que quedar al menos un usuario ADMINISTRATIVO activo: no se puede dar
    ///     de baja, pasar a INACTIVO ni cambiar de rol al último → 409.
    /// Las respuestas nunca incluyen la contraseña.
    /// </summary>
    public class UsuarioUseCase : IUsuarioUseCase
    {
        // Mismo valor que RolesUsuario.Administrativo (capa Api).
        private const string RolAdministrativo = "ADMINISTRATIVO";
        private const string Activo = "ACTIVO";
        private const string Inactivo = "INACTIVO";

        private readonly IUsuarioRepository _usuarios;
        private readonly IUnitOfWork _unitOfWork;

        public UsuarioUseCase(IUsuarioRepository usuarios, IUnitOfWork unitOfWork)
        {
            _usuarios = usuarios;
            _unitOfWork = unitOfWork;
        }

        public async Task<UsuarioDto> CrearAsync(UsuarioCrearDto dto)
        {
            var nombre = dto.UsuarioNombre.Trim().ToUpper();

            if (await _usuarios.ExisteNombreAsync(nombre))
                throw new ReglaNegocioException($"Ya existe un usuario con el nombre {nombre}.");

            var rol = await _usuarios.ObtenerRolAsync(dto.Id_Rol)
                ?? throw new RecursoNoEncontradoException($"No existe el rol con el Id {dto.Id_Rol}.");

            var usuario = new Usuario
            {
                UsuarioNombre = nombre,
                Password = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Estado = NormalizarEstado(dto.Estado) ?? Activo,
                Id_Rol = rol.Id_Rol
            };

            _usuarios.Agregar(usuario);
            await _unitOfWork.GuardarCambiosAsync();

            return ADto(usuario, rol.RolNombre);
        }

        public async Task<UsuarioDto> DarDeBajaAsync(int idUsuario)
        {
            var usuario = await _usuarios.ObtenerPorIdAsync(idUsuario)
                ?? throw new RecursoNoEncontradoException("No se encontró el usuario con ese Id.");

            if (!EsActivo(usuario))
                throw new ReglaNegocioException("El usuario ya está dado de baja.");

            await ValidarQueNoSeaElUltimoAdministrativoAsync(usuario);

            usuario.Estado = Inactivo;
            await _unitOfWork.GuardarCambiosAsync();

            return ADto(usuario, usuario.Rol?.RolNombre);
        }

        public async Task<UsuarioDto> ModificarAsync(int idUsuario, UsuarioModificarDto dto)
        {
            var usuario = await _usuarios.ObtenerPorIdAsync(idUsuario)
                ?? throw new RecursoNoEncontradoException("No se encontró el usuario con ese Id.");

            var rolNombre = usuario.Rol?.RolNombre;
            Rol? nuevoRol = null;
            if (dto.Id_Rol.HasValue && dto.Id_Rol.Value != usuario.Id_Rol)
            {
                nuevoRol = await _usuarios.ObtenerRolAsync(dto.Id_Rol.Value)
                    ?? throw new RecursoNoEncontradoException($"No existe el rol con el Id {dto.Id_Rol.Value}.");
            }

            var nuevoEstado = NormalizarEstado(dto.Estado);

            // ¿Deja de ser un administrativo activo? Solo si queda otro.
            var dejaDeSerAdministrativo = nuevoRol is not null && nuevoRol.RolNombre != RolAdministrativo;
            var pasaAInactivo = nuevoEstado == Inactivo;
            if (EsActivo(usuario) && (dejaDeSerAdministrativo || pasaAInactivo))
                await ValidarQueNoSeaElUltimoAdministrativoAsync(usuario);

            if (!string.IsNullOrEmpty(dto.Password))
                usuario.Password = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            if (nuevoRol is not null)
            {
                usuario.Id_Rol = nuevoRol.Id_Rol;
                rolNombre = nuevoRol.RolNombre;
            }

            if (nuevoEstado is not null)
                usuario.Estado = nuevoEstado;

            await _unitOfWork.GuardarCambiosAsync();

            return ADto(usuario, rolNombre);
        }

        /// <summary>
        /// Corta con 409 si el usuario es ADMINISTRATIVO activo y no hay otro: el sistema se
        /// quedaría sin nadie que pueda administrarlo.
        /// </summary>
        private async Task ValidarQueNoSeaElUltimoAdministrativoAsync(Usuario usuario)
        {
            if (usuario.Rol?.RolNombre != RolAdministrativo)
                return;

            if (await _usuarios.ContarActivosConRolAsync(RolAdministrativo, usuario.Id_Usuario) == 0)
                throw new ReglaNegocioException(
                    "No se puede dar de baja ni quitarle el rol al último usuario ADMINISTRATIVO activo: el sistema quedaría sin nadie que pueda administrarlo.");
        }

        private static bool EsActivo(Usuario usuario) =>
            string.Equals(usuario.Estado?.Trim(), Activo, StringComparison.OrdinalIgnoreCase);

        private static string? NormalizarEstado(string? estado) =>
            string.IsNullOrWhiteSpace(estado) ? null : estado.Trim().ToUpper();

        private static UsuarioDto ADto(Usuario usuario, string? rolNombre) => new()
        {
            Id_Usuario = usuario.Id_Usuario,
            UsuarioNombre = usuario.UsuarioNombre,
            Estado = usuario.Estado,
            Id_Rol = usuario.Id_Rol,
            RolNombre = rolNombre
        };
    }
}
