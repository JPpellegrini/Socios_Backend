using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    public interface IDetalleMovimientoRepository
    {
        /// <summary>Trae el detalle de movimiento por su nombre exacto (ej. "CUOTA SOCIO"). Null si no existe.</summary>
        Task<DetalleMovimiento?> ObtenerPorNombreAsync(string nombre);

        /// <summary>Trae el detalle de movimiento (motivo) por su Id. Null si no existe.</summary>
        Task<DetalleMovimiento?> ObtenerPorIdAsync(int idDetmov);

        /// <summary>Detalles de movimiento (motivos) con esos nombres exactos. Solo lectura.</summary>
        Task<List<DetalleMovimiento>> ListarPorNombresAsync(IEnumerable<string> nombres);
    }
}
