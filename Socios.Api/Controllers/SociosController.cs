using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Socios;

namespace Socios.Api.Controllers
{
    [ApiController]
    [Route("api/v1/socios")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class SociosController : ControllerBase
    {
        private readonly ISocioRepository _socioRepository;
        private readonly ISocioUseCase _socioUseCase;
        private readonly ISocioReingresoUseCase _reingresoUseCase;

        public SociosController(ISocioRepository socioRepository, ISocioUseCase socioUseCase,
            ISocioReingresoUseCase reingresoUseCase)
        {
            _socioRepository = socioRepository;
            _socioUseCase = socioUseCase;
            _reingresoUseCase = reingresoUseCase;
        }

        /// <summary>
        /// Lista los socios para la pantalla "Socios".
        /// Filtros (todos opcionales, combinados con AND):
        ///   - busqueda: coincidencia parcial por Nombre o Apellido.
        ///   - dni: coincidencia parcial por DNI.
        ///   - incluirInactivos: false (default) solo ACTIVOS; true incluye INACTIVOS.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> BuscarSociosAsync([FromBody] SocioFiltroDto filtro)
        {
            var socios = await _socioRepository.BuscarAsync(filtro);

            return Ok(socios);
        }

        /// <summary>
        /// Busca socios elegibles para asignarles un nicho: solo ACTIVOS y con sepelio ("SI").
        /// El parámetro 'busqueda' (opcional) matchea, en un solo campo, por Nombre, Apellido o DNI.
        /// Sin coincidencias devuelve 200 con lista vacía.
        /// </summary>
        [HttpGet("asignables-nicho")]
        public async Task<IActionResult> BuscarAsignablesNichoAsync([FromQuery] string? busqueda)
        {
            var socios = await _socioRepository.BuscarAsignablesNichoAsync(busqueda);

            return Ok(socios);
        }

        /// <summary>
        /// Da de alta un socio. La orquestación (crear o reutilizar la entidad, evitar
        /// duplicados, armar el socio + tipo + contactos y confirmar todo en una sola
        /// transacción) vive en el caso de uso, no acá.
        ///
        /// El controlador solo recibe la solicitud y devuelve la respuesta:
        ///   - Las validaciones de formato las aplica [ApiController] → 400 automático.
        ///   - Las reglas de negocio (ej: "ya es socio") las maneja el ExceptionMiddleware → 409.
        /// </summary>
        [HttpPost("crear")]
        public async Task<IActionResult> CrearSocioAsync([FromBody] SocioCrearDto dto)
        {
            var idSocio = await _socioUseCase.CrearAsync(dto);

            return Ok(new { idSocio });
        }

        /// <summary>
        /// Trae un socio por su Id con todos sus datos, para cargar la pantalla de alta
        /// en modo visualizar/modificar. Devuelve 404 si el socio no existe.
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> VisualizarSocioAsync(int id)
        {
            var socio = await _socioUseCase.VisualizarAsync(id);

            if (socio is null)
                return NotFound(new { mensaje = "No se encontró el socio solicitado." });

            return Ok(socio);
        }

        [HttpPost("baja")]
        public async Task<IActionResult> DarDeBajaSocioAsync([FromBody] SocioBajaDto dto)
        {
            await _socioUseCase.BajaAsync(dto);

            return Ok(new { mensaje = "El socio fue dado de baja correctamente." });
        }

        /// <summary>
        /// Vista previa del proceso de baja por morosidad: socios ACTIVOS que hoy adeudan 6 meses o
        /// más (meses con cuotas de socio o sepelio vencidas e impagas), con el período adeudado más
        /// antiguo. No modifica nada. Sin socios → 200 con la lista vacía.
        /// </summary>
        [HttpGet("morosidad")]
        public async Task<IActionResult> ListarMorososAsync()
        {
            return Ok(await _socioUseCase.ListarMorososAsync());
        }

        /// <summary>
        /// Ejecuta el proceso de baja por morosidad (botón de la pantalla): a los socios de la vista
        /// previa los pasa a INACTIVO con una baja por MORA de hoy, desde la que corre el plazo del
        /// reingreso. Devuelve los socios dados de baja (lista vacía si no había ninguno).
        /// </summary>
        [HttpPost("morosidad/bajas")]
        public async Task<IActionResult> DarDeBajaMorososAsync()
        {
            return Ok(await _socioUseCase.DarDeBajaMorososAsync());
        }

        /// <summary>
        /// Simula el reingreso de un socio dado de baja por morosidad, a la fecha de hoy, sin
        /// modificar nada: modalidad que corresponde, cuotas a cobrar y total (CONTINUIDAD, menos
        /// de 6 meses desde la baja) o cuotas a anular y situación del sepelio (NUEVO, 6 meses o más).
        ///   - Socio inexistente → 404.
        ///   - Socio activo, baja que no fue por MORA, ya reingresado una vez o datos de sepelio
        ///     incompletos para calcular la cuota → 409.
        /// </summary>
        [HttpGet("reingreso/{idSocio:int}")]
        public async Task<IActionResult> SimularReingresoAsync(int idSocio)
        {
            return Ok(await _reingresoUseCase.SimularAsync(idSocio));
        }

        /// <summary>
        /// Reingresa a un socio dado de baja por morosidad (una sola vez por socio).
        ///   - CONTINUIDAD: cobra en la caja abierta del usuario todas las cuotas de socio y sepelio
        ///     adeudadas y las de los meses de inactividad (que genera), y reactiva al socio. Requiere
        ///     idMetodoPago (e idCuenta si no es efectivo) e importeConfirmado igual al total de la
        ///     simulación; sin el pago total no se reingresa.
        ///   - NUEVO: anula las cuotas de socio y sepelio adeudadas, aplica el tope de 70 años al
        ///     sepelio y reactiva al socio; la carencia de sepelio reinicia desde el reingreso.
        /// Mismos errores que la simulación, más: sin caja abierta, sin método de pago o importe
        /// confirmado distinto del total → 409; método de pago o cuenta inexistente → 404.
        /// </summary>
        [HttpPost("reingreso")]
        public async Task<IActionResult> ReingresarAsync([FromBody] SocioReingresoDto dto)
        {
            var idUsuario = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return Ok(await _reingresoUseCase.ReingresarAsync(dto, idUsuario));
        }

        /// <summary>
        /// Modifica los datos editables de un socio (domicilio, datos de socio y contactos).
        /// La orquestación vive en el caso de uso; acá solo se recibe la solicitud.
        ///   - Validaciones de formato → 400 (via [ApiController]).
        ///   - Socio inexistente       → 404 (RecursoNoEncontradoException → ExceptionMiddleware).
        /// </summary>
        [HttpPut("modificar")]
        public async Task<IActionResult> ModificarSocioAsync([FromBody] SocioModificarDto dto)
        {
            await _socioUseCase.ModificarAsync(dto);

            return Ok(new { mensaje = "El socio fue modificado correctamente." });
        }

    }
}
