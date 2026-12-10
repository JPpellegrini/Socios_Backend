using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>Filtros de la consulta de auditoría de cambios de tope de edad. Todos opcionales.</summary>
    public class AuditoriaEdadTopeFiltroDto
    {
        /// <summary>"A" o "B". Vacío = todos los planes.</summary>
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

    /// <summary>Un cambio del tope de edad de un plan de sepelio.</summary>
    public class AuditoriaEdadTopeDto
    {
        public int IdAuditoria { get; set; }
        public DateTime FechaHora { get; set; }
        public int IdUsuario { get; set; }
        public string Usuario { get; set; } = null!;
        public string Plan { get; set; } = null!;
        public int EdadTopeAnterior { get; set; }
        public int EdadTopeNueva { get; set; }
    }
}
