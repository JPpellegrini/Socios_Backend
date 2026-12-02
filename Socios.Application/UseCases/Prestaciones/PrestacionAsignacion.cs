using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.Prestaciones
{
    /// <summary>
    /// Regla común para asignar una prestación a un proveedor o colaborador.
    /// </summary>
    public static class PrestacionAsignacion
    {
        /// <summary>
        /// La prestación tiene que existir, estar ACTIVA y ser del tipo que corresponde a quien
        /// la recibe (<paramref name="tipoRequerido"/>): COLABORACION para un colaborador (lo que
        /// aporta al Centro), SERVICIO para un proveedor (lo que el Centro le paga). Así la caja
        /// nunca recibe una colaboración con un servicio ni un pago a proveedor con una colaboración.
        ///
        /// Excepción: al modificar, si se deja la misma prestación que ya tenía
        /// (<paramref name="idPrestacionActual"/>), se acepta aunque después se haya dado de baja,
        /// para poder editar los demás datos sin obligar a cambiar el servicio. El tipo de una
        /// prestación en uso no se puede cambiar (ver PrestacionUseCase.ModificarAsync), así que
        /// la que ya tenía sigue siendo del tipo correcto.
        /// </summary>
        public static async Task ValidarAsync(IPrestacionRepository prestaciones, int idPrestacion, string tipoRequerido, int? idPrestacionActual = null)
        {
            var datos = await prestaciones.ObtenerTipoYEstadoAsync(idPrestacion)
                ?? throw new ReglaNegocioException($"No existe una prestación con el Id {idPrestacion} para asignar como servicio prestado.");

            if (idPrestacion == idPrestacionActual)
                return;

            if (datos.Estado != Prestacion.EstadoActiva)
                throw new ReglaNegocioException("La prestación indicada está inactiva y no se puede asignar como servicio prestado.");

            if (datos.Tipo != tipoRequerido)
                throw new ReglaNegocioException(tipoRequerido == Prestacion.TipoColaboracion
                    ? "A un colaborador solo se le pueden asignar prestaciones de tipo COLABORACION."
                    : "A un proveedor solo se le pueden asignar prestaciones de tipo SERVICIO.");
        }
    }
}
