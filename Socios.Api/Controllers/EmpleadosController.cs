using Microsoft.AspNetCore.Authorization;
using Socios.Api.Authentication;
using Microsoft.AspNetCore.Mvc;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;

namespace Socios.API.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    [Authorize(Policy = Politicas.SoloAdministrativo)]
    public class EmpleadosController : ControllerBase
    {
        private readonly IEmpleadoUseCase _empleados;

        public EmpleadosController(IEmpleadoUseCase empleados)
        {
            _empleados = empleados;
        }

        /// <summary>
        /// Alta de empleado
        /// </summary>
        [HttpPost("alta")]
        public async Task<IActionResult> CrearEmpleadoAsync([FromBody] EmpleadoCrearDto dto)
        {
            var idEntidad = await _empleados.CrearAsync(dto);

            return Ok( new {id = idEntidad , mensaje = $"Empleado {dto.Nombre} {dto.Apellido} creado correctamente." });
        }

        /// <summary>
        /// Detalle de un empleado por Id de entidad, activo o dado de baja: datos personales,
        /// domicilio, teléfonos, emails, estado y fecha de alta.
        ///   - La entidad no existe o nunca fue empleado → 404.
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerEmpleadoAsync(int id)
        {
            var empleado = await _empleados.VisualizarAsync(id);

            if (empleado is null)
                return NotFound(new { mensaje = $"No se encontró el empleado con IdEntidad {id}." });

            return Ok(empleado);
        }

        /// <summary>
        /// Da de baja un empleado: recibe el Id de la entidad y el motivo; pasa a INACTIVO y
        /// registra la baja con la fecha de hoy.
        ///   - Validaciones de formato  → 400.
        ///   - La entidad no es empleado → 404.
        ///   - Ya estaba dado de baja    → 409.
        /// </summary>
        [HttpPost("baja")]
        public async Task<IActionResult> DarDeBajaEmpleadoAsync([FromBody] EmpleadoBajaDto dto)
        {
            await _empleados.BajaAsync(dto);

            return Ok(new { mensaje = "El empleado fue dado de baja correctamente." });
        }

        /// <summary>
        /// Modificar empleado. Solo cambia los datos informados; teléfonos y emails reemplazan
        /// a los actuales.
        ///   - Validaciones de formato                   → 400.
        ///   - La entidad no es empleado / ciudad inexistente → 404.
        ///   - DNI o CUIT/CUIL de otra persona             → 409.
        /// </summary>
        [HttpPut("modificar")]
        public async Task<IActionResult> ModificarEmpleadoAsync([FromBody] EmpleadoModificarDto dto)
        {
            await _empleados.ModificarAsync(dto);

            return Ok(new { mensaje = $"Empleado {dto.IdEntidad} modificado correctamente." });
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> BuscarEmpleadoAsync([FromQuery] string? busqueda)
        {
            var empleados = await _empleados.BuscarAsync(busqueda);

            if (empleados == null || !empleados.Any())
                return NotFound(new { mensaje = "No se encontraron empleados con ese filtro." });

            return Ok(empleados);
        }

        /// <summary>
        /// Reactiva un empleado dado de baja: recibe el Id de la entidad y pasa su estado a ACTIVO.
        ///   - Entidad sin empleado → 404 (RecursoNoEncontradoException).
        ///   - Empleado ya activo   → 409 (ReglaNegocioException).
        /// </summary>
        [HttpPost("reactivar")]
        public async Task<IActionResult> ReactivarEmpleadoAsync([FromBody] EmpleadoReactivarDto dto)
        {
            await _empleados.ReactivarAsync(dto);

            return Ok(new { mensaje = "El empleado fue reactivado correctamente." });
        }

    }
}
