using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Usuarios;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/usuarios")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IUsuarioUseCase _usuarios;

        public UsuariosController(IUsuarioRepository usuarioRepository, IUsuarioUseCase usuarios)
        {
            _usuarioRepository = usuarioRepository;
            _usuarios = usuarios;
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> BuscarUsuarioAsync([FromQuery] UsuarioFiltroDto filtro)
        {
            var usuario = await _usuarioRepository.BuscarUsuarioAsync(filtro);

            if (usuario == null || !usuario.Any())
                return NotFound("Este usuario no existe.");

            return Ok(usuario);
        }

        /// <summary>
        /// Alta de usuario. Devuelve el usuario creado, sin la contraseña.
        ///   - Validaciones de formato   → 400.
        ///   - Rol inexistente            → 404.
        ///   - Nombre de usuario repetido → 409.
        /// </summary>
        [HttpPost("alta")]
        public async Task<IActionResult> CrearUsuarioAsync([FromBody] UsuarioCrearDto dto)
        {
            var usuario = await _usuarios.CrearAsync(dto);
            return Ok(usuario);
        }

        /// <summary>
        /// Baja de usuario (pasa a INACTIVO).
        ///   - Usuario inexistente                            → 404.
        ///   - Ya dado de baja / último ADMINISTRATIVO activo → 409.
        /// </summary>
        [HttpPost("baja/{id:int}")]
        public async Task<IActionResult> BajaUsuario(int id)
        {
            var usuario = await _usuarios.DarDeBajaAsync(id);
            return Ok(new { mensaje = "Usuario dado de baja correctamente", usuario });
        }

        /// <summary>
        /// Modificación de usuario: contraseña, rol y estado, todos opcionales.
        ///   - Validaciones de formato                      → 400.
        ///   - Usuario o rol inexistente                    → 404.
        ///   - Dejaría al sistema sin ADMINISTRATIVO activo → 409.
        /// </summary>
        [HttpPut("modificar/{id:int}")]
        public async Task<IActionResult> ModificarUsuario(int id, [FromBody] UsuarioModificarDto dto)
        {
            var usuario = await _usuarios.ModificarAsync(id, dto);
            return Ok(new { mensaje = "Usuario modificado correctamente", usuario });
        }
    }
}
