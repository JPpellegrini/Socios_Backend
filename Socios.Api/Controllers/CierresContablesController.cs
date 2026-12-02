using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/cierres-contables")]
    [Authorize]
    public class CierresContablesController : ControllerBase
    {
        private readonly ICierreContableRepository _cierreContableRepository;

        public CierresContablesController(ICierreContableRepository cierreContableRepository)
        {
            _cierreContableRepository = cierreContableRepository;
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
    }
}
