using System.ComponentModel.DataAnnotations;
using Socios.Application.Validations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Datos de la pantalla "Movimiento": ingresos y egresos que no son cobro de cuotas ni
    /// transferencias (colaboraciones, alquiler del salón, pagos a proveedores y empleados,
    /// ajustes de diferencia). Usuario y fecha/hora no se reciben: salen del login y del servidor
    /// (única excepción: el ajuste admite una fecha anterior, ver <see cref="Fecha"/>).
    /// Qué se exige de cada campo depende del motivo (ver GET api/v1/caja/movimientos/motivos).
    /// </summary>
    public class MovimientoCajaCrearDto : IValidatableObject
    {
        /// <summary>Motivo (detalle de movimiento). Define el tipo, la entidad y si lleva prestación.</summary>
        [Required(ErrorMessage = "El motivo es obligatorio.")]
        public int? IdMotivo { get; set; }

        /// <summary>
        /// INGRESO o EGRESO. Solo se elige en el AJUSTE (sobrante = INGRESO, faltante = EGRESO);
        /// en los demás motivos lo fija el motivo y, si se envía, tiene que coincidir.
        /// El null en la lista es obligatorio: [AllowedValues] rechaza null si no está.
        /// </summary>
        [AllowedValues(null, "INGRESO", "EGRESO", ErrorMessage = "El tipo debe ser INGRESO o EGRESO.")]
        public string? Tipo { get; set; }

        /// <summary>Entidad del movimiento. No se envía en el AJUSTE (es siempre el Centro).</summary>
        public int? IdEntidad { get; set; }

        [Required(ErrorMessage = "El importe es obligatorio.")]
        public decimal? Importe { get; set; }

        [Required(ErrorMessage = "El método de pago es obligatorio.")]
        public int? IdMetodoPago { get; set; }

        /// <summary>Cuenta. Obligatoria si el método no es efectivo (con efectivo es siempre EFECTIVO).</summary>
        public int? IdCuenta { get; set; }

        /// <summary>
        /// Prestación (en COLABORACIÓN y PAGO A PROVEEDOR). Opcional: si no se envía se toma la
        /// asignada al colaborador/proveedor; si se envía, tiene que ser esa.
        /// </summary>
        public int? IdPrestacion { get; set; }

        /// <summary>
        /// Fecha del movimiento (se ignora la hora). SOLO en el AJUSTE DIFERENCIA CAJA y opcional:
        /// sin valor se usa la fecha y hora actuales. Tiene que estar dentro de los últimos 5 días
        /// hábiles contando hoy (lunes a viernes, sin descontar feriados; el viernes 04/12 la más
        /// antigua es el lunes 30/11) y no puede caer en un mes ni en un ejercicio ya cerrados.
        /// </summary>
        public DateTime? Fecha { get; set; }

        /// <summary>Comentario opcional de la cajera.</summary>
        [MaxLength(150, ErrorMessage = "La observación admite como máximo 150 caracteres.")]
        public string? Observacion { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Importe.HasValue && Importe.Value == 0)
                yield return new ValidationResult("El importe debe ser mayor a cero.", new[] { nameof(Importe) });

            foreach (var error in ValidacionSaldoEfectivo.Validar(Importe, nameof(Importe), "importe"))
                yield return error;
        }
    }
}
