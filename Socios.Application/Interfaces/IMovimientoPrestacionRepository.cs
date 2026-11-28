using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    /// <summary>
    /// Vínculo entre un movimiento de caja y la prestación a la que corresponde (ej. una
    /// colaboración de PODOLOGÍA o el pago al proveedor de un servicio). Sirve para saber cuánto
    /// se movió por cada prestación.
    /// </summary>
    public interface IMovimientoPrestacionRepository
    {
        /// <summary>Marca el vínculo para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(MovimientoPrestacion vinculo);
    }
}
