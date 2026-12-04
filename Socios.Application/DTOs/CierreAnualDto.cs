using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Año a cerrar (POST api/v1/cierres-contables/anual). El ejercicio es el año calendario.
    /// Usuario y fecha/hora no se reciben: salen del login y del servidor.
    /// </summary>
    public class CierreAnualDto
    {
        [Required(ErrorMessage = "El año es obligatorio.")]
        [Range(2000, 2100, ErrorMessage = "El año no es válido.")]
        public int? Anio { get; set; }
    }
}
