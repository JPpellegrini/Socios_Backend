using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Filtros de la consulta de cierres contables (GET api/v1/cierres-contables). Ambos son
    /// opcionales: sin fechas se traen todos los cierres. Las fechas filtran por la fecha y hora
    /// en que se EJECUTÓ el cierre (Fechor), no por el período cerrado.
    /// </summary>
    public class CierreContableFiltroDto : IValidatableObject
    {
        /// <summary>Desde esta fecha inclusive (se ignora la hora). Sin valor: sin límite inferior.</summary>
        public DateTime? FechaDesde { get; set; }

        /// <summary>Hasta esta fecha inclusive (todo el día). Sin valor: sin límite superior.</summary>
        public DateTime? FechaHasta { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (FechaDesde.HasValue && FechaHasta.HasValue && FechaDesde.Value.Date > FechaHasta.Value.Date)
                yield return new ValidationResult(
                    "La fecha desde no puede ser posterior a la fecha hasta.",
                    new[] { nameof(FechaDesde) });
        }
    }
}
