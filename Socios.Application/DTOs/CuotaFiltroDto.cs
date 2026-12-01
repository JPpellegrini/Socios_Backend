using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Filtros de la búsqueda de cuotas.
    /// Se enlaza desde el query string del endpoint GET /api/v1/cuotas.
    /// Todos los filtros son opcionales y se combinan con AND.
    /// </summary>
    public class CuotaFiltroDto : IValidatableObject
    {
        /// <summary>
        /// Campo único de socio: matchea (contiene, case-insensitive) por Nombre,
        /// Apellido o Documento (DNI). Vacío no filtra.
        /// </summary>
        public string? Busqueda { get; set; }

        /// <summary>
        /// Tipo de cuota a filtrar por concepto. Valores válidos: SOCIO, SEPELIO, NICHO.
        /// "TODOS" (o no enviar el parámetro) no filtra.
        /// El null en la lista es obligatorio: [AllowedValues] rechaza null si no está.
        /// </summary>
        [AllowedValues(null, "TODOS", "SOCIO", "SEPELIO", "NICHO",
            ErrorMessage = "El tipo de cuota debe ser TODOS, SOCIO, SEPELIO o NICHO.")]
        public string? TipoCuota { get; set; }

        /// <summary>
        /// Estado a filtrar: PAGADO, PENDIENTE, VENCIDA o ANULADA. "TODAS" (o no enviar el
        /// parámetro) no filtra. PENDIENTE = sin pagar y todavía no vencida; VENCIDA = sin pagar
        /// con la fecha de vencimiento pasada (se calcula por fecha: en la base sigue PENDIENTE).
        /// El null en la lista es obligatorio: [AllowedValues] rechaza null si no está.
        /// </summary>
        [AllowedValues(null, "TODAS", "PAGADO", "PENDIENTE", "VENCIDA", "ANULADA",
            ErrorMessage = "El estado debe ser TODAS, PAGADO, PENDIENTE, VENCIDA o ANULADA.")]
        public string? Estado { get; set; }

        /// <summary>
        /// Cuotas con fecha de vencimiento desde esta fecha, inclusive (se ignora la hora).
        /// Sin valor: sin límite inferior. Cada fecha es un límite independiente: solo "desde"
        /// trae las que vencen de esa fecha en adelante.
        /// </summary>
        public DateTime? FechaDesde { get; set; }

        /// <summary>
        /// Cuotas con fecha de vencimiento hasta esta fecha, inclusive (se ignora la hora).
        /// Sin valor: sin límite superior.
        /// </summary>
        public DateTime? FechaHasta { get; set; }

        /// <summary>
        /// Si el socio tiene cobrador: SI o NO. "TODOS" (o no enviar el parámetro) no filtra.
        /// El null en la lista es obligatorio: [AllowedValues] rechaza null si no está.
        /// </summary>
        [AllowedValues(null, "TODOS", "SI", "NO",
            ErrorMessage = "El cobrador debe ser TODOS, SI o NO.")]
        public string? Cobrador { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (FechaDesde.HasValue && FechaHasta.HasValue && FechaDesde.Value.Date > FechaHasta.Value.Date)
                yield return new ValidationResult(
                    "La fecha desde no puede ser posterior a la fecha hasta.",
                    new[] { nameof(FechaDesde) });
        }
    }
}
