using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    public class UsuarioCrearDto
    {
        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [RegularExpression(@"^\s*\S.{1,98}\S\s*$", ErrorMessage = "El nombre de usuario debe tener entre 3 y 100 caracteres.")]
        public string UsuarioNombre { get; set; } = null!;

        /// <summary>Texto plano: se guarda hasheado.</summary>
        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(72, MinimumLength = 4, ErrorMessage = "La contraseña debe tener entre 4 y 72 caracteres.")]
        public string Password { get; set; } = null!;

        /// <summary>ACTIVO (por defecto) o INACTIVO.</summary>
        [RegularExpression(@"^\s*(?i:activo|inactivo)\s*$", ErrorMessage = "El estado debe ser ACTIVO o INACTIVO.")]
        public string Estado { get; set; } = "ACTIVO";

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El rol es obligatorio.")]
        public int Id_Rol { get; set; }
    }
}
