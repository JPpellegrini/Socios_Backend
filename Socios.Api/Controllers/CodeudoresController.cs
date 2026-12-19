using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Codeudores;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/codeudores")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class CodeudoresController : ControllerBase
    {
        private readonly ICodeudorUseCase _codeudorUseCase;

        public CodeudoresController(ICodeudorUseCase codeudorUseCase)
        {
            _codeudorUseCase = codeudorUseCase;
        }

        [HttpPost("crear")]
        public async Task<IActionResult> CrearCodeudorAsync([FromBody] CodeudorCrearDto dto)
        {
            var idEntidad = await _codeudorUseCase.CrearAsync(dto);

            return Ok(new { idEntidad });
        }

        /// <summary>
        /// Datos del codeudor para cargar el formulario de modificación, con los socios que avala.
        ///   - La entidad no avala a ningún socio → 404.
        /// </summary>
        [HttpGet("{idEntidad:int}")]
        public async Task<IActionResult> ObtenerCodeudorAsync(int idEntidad)
        {
            return Ok(await _codeudorUseCase.ObtenerAsync(idEntidad));
        }

        /// <summary>
        /// Modifica los datos personales del codeudor (objeto completo: teléfonos y correos
        /// reemplazan a los actuales).
        ///   - Validaciones de formato              → 400.
        ///   - No es codeudor, o ciudad inexistente → 404.
        ///   - DNI de otra persona                  → 409.
        /// </summary>
        [HttpPut("modificar")]
        public async Task<IActionResult> ModificarCodeudorAsync([FromBody] CodeudorModificarDto dto)
        {
            await _codeudorUseCase.ModificarAsync(dto);

            return Ok(new { mensaje = "El codeudor fue modificado correctamente." });
        }

        /// <summary>
        /// Codeudores asignados al socio (por Id de socio).
        ///   - Socio inexistente → 404.
        /// </summary>
        [HttpGet("socio/{idSocio:int}")]
        public async Task<IActionResult> ListarCodeudoresDeSocioAsync(int idSocio)
        {
            return Ok(await _codeudorUseCase.ListarDeSocioAsync(idSocio));
        }

        /// <summary>
        /// Reemplaza los codeudores del socio por la lista enviada (Id de entidad de cada uno).
        /// Para agregar uno, se envían los actuales más el nuevo; para quitar uno, los actuales sin él.
        ///   - Socio inexistente                                     → 404.
        ///   - Lista vacía, entidad inexistente o el propio socio    → 409.
        /// Devuelve la lista resultante.
        /// </summary>
        [HttpPut("socio/{idSocio:int}")]
        public async Task<IActionResult> ReemplazarCodeudoresDeSocioAsync(int idSocio, [FromBody] CodeudoresSocioModificarDto dto)
        {
            var codeudores = await _codeudorUseCase.ReemplazarDeSocioAsync(idSocio, dto);

            return Ok(new { mensaje = "Los codeudores del socio fueron actualizados correctamente.", codeudores });
        }
    }
}
