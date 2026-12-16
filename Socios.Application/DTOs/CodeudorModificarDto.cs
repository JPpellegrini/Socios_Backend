using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Datos para modificar un codeudor (PUT /codeudores/modificar). Son los mismos datos de la
    /// persona que en el alta, más el Id de la entidad a modificar. Se envía el objeto completo:
    /// teléfonos y correos reemplazan a los actuales.
    /// </summary>
    public class CodeudorModificarDto : EntidadCrearDto
    {
        [Required(ErrorMessage = "El Id de la entidad es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El Id de la entidad no es válido.")]
        public int? IdEntidad { get; set; }
    }
}
