using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/buscarentidad")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class EntidadesController : ControllerBase
    {
        private readonly IEntidadRepository _entidadRepository;

        public EntidadesController(IEntidadRepository entidadRepository)
        {
            _entidadRepository = entidadRepository;
        }

        /// <summary>
        /// Busca una entidad por DNI exacto (query string: ?dni=30123456), para autocompletar
        /// datos antes de un alta.
        ///   - dni faltante o con formato inválido → 400.
        ///   - Sin coincidencia                    → 404.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> BuscarEntidadAsync([FromQuery] EntidadFiltroDto filtro)
        {
            var entidad = await _entidadRepository.BuscarAsync(filtro);

            if (entidad == null)
                return NotFound("Entidad no encontrada.");

            return Ok(entidad);
        }

        /// <summary>
        /// Busca una entidad por DNI, Nombre o Apellido.
        /// Devuelve únicamente Nombre, Apellido y DNI.
        /// </summary>
        [HttpGet("buscar")]
        public async Task<IActionResult> BuscarEntidadPorFiltroAsync([FromQuery] EntidadFiltroBasicoDto filtro)
        {
            var entidad = await _entidadRepository.BuscarBasicoAsync(filtro);

            if (entidad == null)
                return NotFound("Entidad no encontrada.");

            return Ok(entidad);
        }
    }
}
