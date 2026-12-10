using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Nichos;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/nichos")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class NichosController : ControllerBase
    {
        private readonly INichoRepository _nichoRepository;
        private readonly INichoUseCase _nichoUseCase;

        public NichosController(INichoRepository nichoRepository, INichoUseCase nichoUseCase)
        {
            _nichoRepository = nichoRepository;
            _nichoUseCase = nichoUseCase;
        }

        /// <summary>
        /// Busca nichos aplicando filtros opcionales: socio (nombre, apellido o DNI),
        /// nicho (sector o número) y estado de ocupación.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> BuscarNichoAsync([FromQuery] NichoFiltroDto filtro)
        {
            var listaNichos = await _nichoRepository.BuscarNichoAsync(filtro);

            // Una búsqueda sin coincidencias es un resultado válido: 200 con lista vacía.
            return Ok(listaNichos);
        }

        /// <summary>
        /// Da de alta un nicho a partir de su sector y número. El nicho nace libre y sin
        /// lápida; el valor se completa después, al asignarlo a un socio.
        ///   - Validaciones de formato        → 400 (via [ApiController]).
        ///   - Sector + número ya existente    → 409 (ReglaNegocioException).
        /// </summary>
        [HttpPost("crear")]
        public async Task<IActionResult> CrearNichoAsync([FromBody] NichoCrearDto dto)
        {
            var idNicho = await _nichoUseCase.CrearAsync(dto);

            return Ok(new { idNicho });
        }

        /// <summary>
        /// Da de baja un nicho (borrado físico). Solo procede si el nicho no está ocupado.
        ///   - Nicho inexistente → 404 (RecursoNoEncontradoException).
        ///   - Nicho ocupado     → 409 (ReglaNegocioException).
        /// </summary>
        [HttpPost("baja")]
        public async Task<IActionResult> DarDeBajaNichoAsync([FromBody] NichoBajaDto dto)
        {
            await _nichoUseCase.BajaAsync(dto);

            return Ok(new { mensaje = "El nicho fue eliminado correctamente." });
        }

        /// <summary>
        /// Asigna un nicho libre a un socio, cargando valor, cuotas, interés y lápida.
        ///   - Validaciones de formato → 400 (via [ApiController]).
        ///   - Nicho inexistente       → 404 (RecursoNoEncontradoException).
        ///   - Nicho ocupado, entidad no socio o falta valor de lápida → 409 (ReglaNegocioException).
        /// </summary>
        [HttpPost("asignar")]
        public async Task<IActionResult> AsignarNichoAsync([FromBody] NichoAsignarDto dto)
        {
            await _nichoUseCase.AsignarAsync(dto);

            return Ok(new { mensaje = "El nicho fue asignado correctamente." });
        }

        /// <summary>
        /// Simula las cuotas del nicho con los mismos datos de financiación del asignar, sin
        /// grabar nada: devuelve cuántas cuotas, el monto de cada una, sus vencimientos y el
        /// total a pagar, para que el cliente lo vea antes de asignar. Es el mismo cálculo que
        /// usa el asignar.
        ///   - Validaciones de formato                              → 400 (via [ApiController]).
        ///   - Falta valor de lápida / primer vencimiento no futuro → 409 (ReglaNegocioException).
        /// </summary>
        [HttpPost("simular-cuotas")]
        public IActionResult SimularCuotas([FromBody] NichoFinanciacionDto dto)
        {
            var simulacion = _nichoUseCase.SimularCuotas(dto);

            return Ok(simulacion);
        }
    }
}
