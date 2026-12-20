using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Baja de colaborador: el Id de la entidad (el mismo que usan la modificación y la reactivación)
    /// y el motivo, que queda registrado en la baja.
    /// </summary>
    public class ColaboradorBajaDto
    {
        [Required(ErrorMessage = "El id de la entidad es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El id de la entidad no es válido.")]
        public int? IdEntidad { get; set; }

        [Required(ErrorMessage = "El motivo es obligatorio.")]
        [StringLength(250, MinimumLength = 3, ErrorMessage = "El motivo debe tener entre 3 y 250 caracteres.")]
        public string Motivo { get; set; } = null!;
    }
}
