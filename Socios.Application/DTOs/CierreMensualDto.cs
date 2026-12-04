using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Mes a cerrar (POST api/v1/cierres-contables/mensual). Usuario y fecha/hora no se reciben:
    /// salen del login y del servidor.
    /// </summary>
    public class CierreMensualDto
    {
        [Required(ErrorMessage = "El mes es obligatorio.")]
        [Range(1, 12, ErrorMessage = "El mes debe estar entre 1 y 12.")]
        public int? Mes { get; set; }

        [Required(ErrorMessage = "El año es obligatorio.")]
        [Range(2000, 2100, ErrorMessage = "El año no es válido.")]
        public int? Anio { get; set; }
    }
}
