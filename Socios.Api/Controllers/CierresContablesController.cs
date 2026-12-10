using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.CierresContables;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/cierres-contables")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class CierresContablesController : ControllerBase
    {
        private readonly ICierreContableRepository _cierreContableRepository;
        private readonly ICierreContableUseCase _cierreContableUseCase;

        public CierresContablesController(
            ICierreContableRepository cierreContableRepository,
            ICierreContableUseCase cierreContableUseCase)
        {
            _cierreContableRepository = cierreContableRepository;
            _cierreContableUseCase = cierreContableUseCase;
        }

        /// <summary>
        /// Consulta de cierres contables (mensuales y anuales) para la grilla de la pantalla Cierres.
        /// Filtros opcionales (query string): fechaDesde/fechaHasta, inclusive, sobre la fecha en que
        /// se ejecutó el cierre. Sin fechas trae todos. Orden: del más reciente al más antiguo.
        /// Solo lectura: va directo al repositorio.
        ///   - Fecha desde posterior a hasta → 400.
        ///   - Sin coincidencias → 200 con lista vacía.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> BuscarAsync([FromQuery] CierreContableFiltroDto filtro)
        {
            var cierres = await _cierreContableRepository.BuscarAsync(filtro);

            return Ok(cierres);
        }

        /// <summary>
        /// Cierre de mes (botón "Cierre de Mes"). Body: { mes, anio }. Usuario y fecha/hora salen
        /// del login y del servidor. Una vez cerrado, no se pueden registrar ajustes con fecha de
        /// ese mes. El cierre es manual: el mes queda abierto hasta que alguien lo cierra.
        ///   - Mes o año faltante o fuera de rango                                  → 400.
        ///   - El mes no terminó / ya está cerrado / el mes anterior no está cerrado
        ///     (los meses se cierran en orden) / hay cajas abiertas desde ese mes /
        ///     es enero y falta el cierre anual del año anterior                    → 409.
        /// </summary>
        [HttpPost("mensual")]
        public async Task<IActionResult> CerrarMesAsync([FromBody] CierreMensualDto dto)
        {
            var resultado = await _cierreContableUseCase.CerrarMesAsync(dto, ObtenerIdUsuario());

            return Ok(resultado);
        }

        /// <summary>
        /// Cierre anual o de ejercicio (botón "Cierre de Ejercicio"). Body: { anio }. El ejercicio
        /// es el año calendario. Usuario y fecha/hora salen del login y del servidor. Sin este
        /// cierre no se puede cerrar enero del año siguiente.
        ///   - Año faltante o fuera de rango                                         → 400.
        ///   - El año no terminó / ya está cerrado / el año anterior no está cerrado
        ///     (los años se cierran en orden) / diciembre de ese año no está cerrado → 409.
        /// </summary>
        [HttpPost("anual")]
        public async Task<IActionResult> CerrarEjercicioAsync([FromBody] CierreAnualDto dto)
        {
            var resultado = await _cierreContableUseCase.CerrarEjercicioAsync(dto, ObtenerIdUsuario());

            return Ok(resultado);
        }

        private int ObtenerIdUsuario() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
