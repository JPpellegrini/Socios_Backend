using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.ConfiguracionCuotas;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/configuracion-cuotas")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class ConfiguracionCuotasController : ControllerBase
    {
        private readonly ITipoCuotaRepository _tipoCuotaRepository;
        private readonly IConfiguracionCuotaUseCase _configuracionCuotaUseCase;
        private readonly IInformeAuditoriaCuotasPdf _informeAuditoriaPdf;
        private readonly IUsuarioRepository _usuarioRepository;

        public ConfiguracionCuotasController(
            ITipoCuotaRepository tipoCuotaRepository,
            IConfiguracionCuotaUseCase configuracionCuotaUseCase,
            IInformeAuditoriaCuotasPdf informeAuditoriaPdf,
            IUsuarioRepository usuarioRepository)
        {
            _tipoCuotaRepository = tipoCuotaRepository;
            _configuracionCuotaUseCase = configuracionCuotaUseCase;
            _informeAuditoriaPdf = informeAuditoriaPdf;
            _usuarioRepository = usuarioRepository;
        }

        /// <summary>
        /// Trae la configuración de cuotas (tipo_cuotas + tipo_planes) para la grilla.
        /// Filtro opcional por concepto: vacío/"todos" (incluye NICHO), "socio" o "sepelio".
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> BuscarConfiguracionAsync([FromQuery] ConfiguracionCuotaFiltroDto filtro)
        {
            var configuracion = await _tipoCuotaRepository.BuscarConfiguracionAsync(filtro);

            // Una búsqueda sin coincidencias es un resultado válido: 200 con lista vacía.
            return Ok(configuracion);
        }

        /// <summary>
        /// Modifica el importe de la cuota del concepto SOCIO. La fecha de última
        /// modificación se actualiza automáticamente.
        ///   - Validaciones de formato          → 400 (via [ApiController]).
        ///   - Tipo de cuota inexistente        → 404 (RecursoNoEncontradoException).
        ///   - El tipo de cuota no es de SOCIO   → 409 (ReglaNegocioException).
        /// </summary>
        [HttpPut("modificar-socio")]
        public async Task<IActionResult> ModificarImporteSocioAsync([FromBody] ConfiguracionCuotaModificarDto dto)
        {
            await _configuracionCuotaUseCase.ModificarImporteSocioAsync(dto, IdUsuarioActual);

            return Ok(new { mensaje = "El importe de la cuota de socio fue modificado correctamente." });
        }

        /// <summary>
        /// Modifica la cuota de SEPELIO "hasta el tope": importe + tope de edad. La fecha de
        /// última modificación se actualiza automáticamente. El tope editado también corre la
        /// frontera que muestra la cuota "más de" del mismo plan.
        ///   - Validaciones de formato (tope fuera de 55 a 85) → 400 (via [ApiController]).
        ///   - Tipo de cuota inexistente                       → 404 (RecursoNoEncontradoException).
        ///   - No es SEPELIO, es la cuota "más de", o el importe supera al de la
        ///     cuota "más de" del mismo plan                   → 409 (ReglaNegocioException).
        /// Antes de llamarlo, el cliente puede mostrar el impacto con simular-sepelio-con-tope.
        /// </summary>
        [HttpPut("modificar-sepelio-con-tope")]
        public async Task<IActionResult> ModificarSepelioHastaAsync([FromBody] SepelioHastaModificarDto dto)
        {
            await _configuracionCuotaUseCase.ModificarSepelioHastaAsync(dto, IdUsuarioActual);

            return Ok(new { mensaje = "La cuota de sepelio (con tope) fue modificada correctamente." });
        }

        /// <summary>
        /// Modifica la cuota de SEPELIO "más de" (sin tope de edad propio): solo el importe.
        /// La fecha de última modificación se actualiza automáticamente.
        ///   - Validaciones de formato                       → 400 (via [ApiController]).
        ///   - Tipo de cuota inexistente                     → 404 (RecursoNoEncontradoException).
        ///   - No es SEPELIO, es la cuota "hasta el tope", o el importe es menor
        ///     al de la cuota "hasta" del mismo plan             → 409 (ReglaNegocioException).
        /// </summary>
        [HttpPut("modificar-sepelio-sin-tope")]
        public async Task<IActionResult> ModificarSepelioMasDeAsync([FromBody] SepelioMasDeModificarDto dto)
        {
            await _configuracionCuotaUseCase.ModificarSepelioMasDeAsync(dto, IdUsuarioActual);

            return Ok(new { mensaje = "La cuota de sepelio (más de) fue modificada correctamente." });
        }

        /// <summary>
        /// Auditoría de los cambios de importe de las cuotas (SOCIO y SEPELIO): fecha y hora,
        /// usuario, concepto, plan y tramo (en sepelio), importe anterior y nuevo, del más
        /// reciente al más antiguo. Filtros opcionales: concepto (SOCIO / SEPELIO), plan (A / B),
        /// usuario (idUsuario) y rango de fechas (ambas inclusive).
        ///   - Concepto o plan inválido, o desde > hasta → 400.
        ///   - Usuario inexistente → 404.
        ///   - Sin registros → 200 con lista vacía.
        /// </summary>
        [HttpGet("auditoria-importe-cuota")]
        public async Task<IActionResult> AuditoriaImporteCuotaAsync([FromQuery] AuditoriaImporteCuotaFiltroDto filtro)
        {
            var (error, _) = await ValidarFiltroAuditoriaAsync(filtro.FechaDesde, filtro.FechaHasta, filtro.IdUsuario);
            if (error is not null)
                return error;

            return Ok(await _configuracionCuotaUseCase.ListarAuditoriaImporteCuotaAsync(filtro));
        }

        /// <summary>
        /// Mismo informe que GET auditoria-importe-cuota, en PDF (A4 vertical), con los filtros
        /// aplicados y la variación de cada cambio. Se devuelve "inline" para verlo en el navegador.
        /// </summary>
        [HttpGet("auditoria-importe-cuota/pdf")]
        public async Task<IActionResult> AuditoriaImporteCuotaPdfAsync([FromQuery] AuditoriaImporteCuotaFiltroDto filtro)
        {
            var (error, usuario) = await ValidarFiltroAuditoriaAsync(filtro.FechaDesde, filtro.FechaHasta, filtro.IdUsuario);
            if (error is not null)
                return error;

            var registros = await _configuracionCuotaUseCase.ListarAuditoriaImporteCuotaAsync(filtro);
            var pdf = _informeAuditoriaPdf.GenerarImporteCuota(registros, filtro, usuario);

            Response.Headers.ContentDisposition = $"inline; filename=\"auditoria-importe-cuotas-{DateTime.Now:yyyyMMdd}.pdf\"";
            return File(pdf, "application/pdf");
        }

        /// <summary>
        /// Usuarios para el desplegable del filtro de las auditorías de cuotas: los que pueden
        /// modificar valores de cuota (rol ADMINISTRATIVO) y, por si cambiaron de rol, cualquiera
        /// que figure en alguna de las dos auditorías. Activos e inactivos, porque un usuario dado
        /// de baja puede tener cambios registrados. Un CONSULTOR sin cambios no aparece.
        /// </summary>
        [HttpGet("auditoria/usuarios")]
        public async Task<IActionResult> UsuariosAuditoriaAsync()
        {
            return Ok(await _usuarioRepository.ListarParaAuditoriaCuotasAsync(RolesUsuario.Administrativo));
        }

        /// <summary>
        /// Validaciones comunes de los filtros de auditoría. Devuelve el error a responder (o null)
        /// y el nombre del usuario filtrado, que se muestra en el PDF.
        /// </summary>
        private async Task<(IActionResult? Error, string? Usuario)> ValidarFiltroAuditoriaAsync(
            DateTime? fechaDesde, DateTime? fechaHasta, int? idUsuario)
        {
            if (fechaDesde.HasValue && fechaHasta.HasValue && fechaDesde.Value.Date > fechaHasta.Value.Date)
                return (BadRequest("La fecha desde no puede ser posterior a la fecha hasta."), null);

            if (!idUsuario.HasValue)
                return (null, null);

            var usuario = await _usuarioRepository.ObtenerNombreAsync(idUsuario.Value);
            return usuario is null
                ? (NotFound($"No existe el usuario {idUsuario.Value}."), null)
                : (null, usuario);
        }

        /// <summary>
        /// Usuario autenticado (lo asigna BasicAuthenticationHandler en el claim NameIdentifier):
        /// queda registrado en la auditoría de los cambios de tope e importe.
        /// </summary>
        private int IdUsuarioActual => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        /// <summary>
        /// Auditoría de los cambios del tope de edad (rango etario) de los planes de sepelio:
        /// fecha y hora, usuario, plan, valor anterior y valor nuevo, del más reciente al más
        /// antiguo. Filtros opcionales: plan (A / B), usuario (idUsuario) y rango de fechas
        /// (ambas inclusive). Plan inválido o desde > hasta → 400; usuario inexistente → 404.
        /// Sin registros → 200 con lista vacía.
        /// </summary>
        [HttpGet("auditoria-edad-tope")]
        public async Task<IActionResult> AuditoriaEdadTopeAsync([FromQuery] AuditoriaEdadTopeFiltroDto filtro)
        {
            var (error, _) = await ValidarFiltroAuditoriaAsync(filtro.FechaDesde, filtro.FechaHasta, filtro.IdUsuario);
            if (error is not null)
                return error;

            return Ok(await _configuracionCuotaUseCase.ListarAuditoriaEdadTopeAsync(filtro));
        }

        /// <summary>
        /// Mismo informe que GET auditoria-edad-tope, en PDF (A4 vertical), con los filtros
        /// aplicados y la variación de cada cambio. Se devuelve "inline" para verlo en el navegador.
        /// </summary>
        [HttpGet("auditoria-edad-tope/pdf")]
        public async Task<IActionResult> AuditoriaEdadTopePdfAsync([FromQuery] AuditoriaEdadTopeFiltroDto filtro)
        {
            var (error, usuario) = await ValidarFiltroAuditoriaAsync(filtro.FechaDesde, filtro.FechaHasta, filtro.IdUsuario);
            if (error is not null)
                return error;

            var registros = await _configuracionCuotaUseCase.ListarAuditoriaEdadTopeAsync(filtro);
            var pdf = _informeAuditoriaPdf.GenerarEdadTope(registros, filtro, usuario);

            Response.Headers.ContentDisposition = $"inline; filename=\"auditoria-edad-tope-{DateTime.Now:yyyyMMdd}.pdf\"";
            return File(pdf, "application/pdf");
        }

        /// <summary>
        /// Simula, SIN GUARDAR, el cambio de la cuota de SEPELIO "hasta el tope" (mismo cuerpo que
        /// modificar-sepelio-con-tope): socios activos del plan que cambiarían de tramo y
        /// recaudación mensual estimada antes y después. Pensado para mostrar el impacto y pedir
        /// confirmación antes de llamar a modificar-sepelio-con-tope.
        ///   - Validaciones de formato (tope fuera de 55 a 85, importe negativo) → 400.
        ///   - Tipo de cuota inexistente                                       → 404.
        ///   - No es SEPELIO "hasta", o el importe supera al de la cuota "más de" → 409.
        /// </summary>
        [HttpPost("simular-sepelio-con-tope")]
        public async Task<IActionResult> SimularSepelioHastaAsync([FromBody] SepelioHastaModificarDto dto)
        {
            return Ok(await _configuracionCuotaUseCase.SimularSepelioHastaAsync(dto));
        }

        /// <summary>
        /// Simula, SIN GUARDAR, el cambio de importe de la cuota de SEPELIO "más de" (mismo cuerpo
        /// que modificar-sepelio-sin-tope): recaudación mensual estimada antes y después.
        ///   - Validaciones de formato                                          → 400.
        ///   - Tipo de cuota inexistente                                        → 404.
        ///   - No es SEPELIO "más de", o el importe es menor al de la cuota "hasta" → 409.
        /// </summary>
        [HttpPost("simular-sepelio-sin-tope")]
        public async Task<IActionResult> SimularSepelioMasDeAsync([FromBody] SepelioMasDeModificarDto dto)
        {
            return Ok(await _configuracionCuotaUseCase.SimularSepelioMasDeAsync(dto));
        }
    }
}
