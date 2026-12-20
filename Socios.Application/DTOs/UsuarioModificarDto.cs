using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>Modificación de usuario: solo se cambia lo que viene informado.</summary>
    public class UsuarioModificarDto
    {
        /// <summary>Opcional. Texto plano: se guarda hasheado.</summary>
        [StringLength(72, MinimumLength = 4, ErrorMessage = "La contraseña debe tener entre 4 y 72 caracteres.")]
        public string? Password { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El rol no es válido.")]
        public int? Id_Rol { get; set; }

        /// <summary>Opcional: ACTIVO o INACTIVO.</summary>
        [RegularExpression(@"^\s*(?i:activo|inactivo)\s*$", ErrorMessage = "El estado debe ser ACTIVO o INACTIVO.")]
        public string? Estado { get; set; }
    }
}
