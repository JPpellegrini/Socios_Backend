using Socios.Application.DTOs;

namespace Socios.Application.Interfaces
{
    public interface IEmpleadoUseCase
    {
        /// <summary>
        /// Alta de empleado. Devuelve el Id_Entidad generado.
        /// </summary>
        Task<int> CrearAsync(EmpleadoCrearDto dto);

        /// <summary>
        /// Visualizar un empleado por IdEntidad.
        /// </summary>
        Task<EmpleadoDto?> VisualizarAsync(int idEntidad);

        /// <summary>
        /// Dar de baja un empleado por Id de entidad.
        /// </summary>
        Task BajaAsync(EmpleadoBajaDto dto);

        /// <summary>
        /// Modificar datos de un empleado existente.
        /// </summary>
        Task ModificarAsync(EmpleadoModificarDto dto);
        Task<List<EmpleadoDto>> BuscarAsync(string? busqueda);
        Task ReactivarAsync(EmpleadoReactivarDto dto);
    }
}