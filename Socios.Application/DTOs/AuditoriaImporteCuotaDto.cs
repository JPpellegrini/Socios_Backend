using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>Filtros de la consulta de auditoría de cambios de importe. Todos opcionales.</summary>
    public class AuditoriaImporteCuotaFiltroDto
    {
        /// <summary>"SOCIO" o "SEPELIO". Vacío = ambos.</summary>
        [AllowedValues(null, "", "SOCIO", "SEPELIO", "socio", "sepelio", ErrorMessage = "El concepto debe ser 'SOCIO' o 'SEPELIO'.")]
        public string? Concepto { get; set; }

        /// <summary>"A" o "B" (solo aplica a las cuotas de sepelio). Vacío = todos los planes.</summary>
        [AllowedValues(null, "", "A", "B", "a", "b", ErrorMessage = "El plan debe ser 'A' o 'B'.")]
        public string? Plan { get; set; }

        /// <summary>Usuario que hizo el cambio (del desplegable auditoria/usuarios). Vacío = todos.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "El usuario indicado no es válido.")]
        public int? IdUsuario { get; set; }

        /// <summary>Desde esta fecha (inclusive).</summary>
        public DateTime? FechaDesde { get; set; }

        /// <summary>Hasta esta fecha (inclusive: se toma el día completo).</summary>
        public DateTime? FechaHasta { get; set; }
    }

    /// <summary>Un cambio del importe de un tipo de cuota.</summary>
    public class AuditoriaImporteCuotaDto
    {
        public int IdAuditoria { get; set; }
        public DateTime FechaHora { get; set; }
        public int IdUsuario { get; set; }
        public string Usuario { get; set; } = null!;
        public int IdTipoCuota { get; set; }

        /// <summary>SOCIO o SEPELIO.</summary>
        public string Concepto { get; set; } = null!;

        /// <summary>Plan (A o B) de la cuota de sepelio; null en la cuota de socio.</summary>
        public string? Plan { get; set; }

        /// <summary>Tramo de la cuota de sepelio ("HASTA" o "MAS DE"); null en la cuota de socio.</summary>
        public string? Tramo { get; set; }

        public decimal ImporteAnterior { get; set; }
        public decimal ImporteNuevo { get; set; }
    }
}
