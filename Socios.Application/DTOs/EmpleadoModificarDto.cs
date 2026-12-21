using System.ComponentModel.DataAnnotations;
using Socios.Application.Validations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Modificación de empleado. Los datos personales y de domicilio son opcionales: solo se
    /// cambian los que vienen informados. Teléfonos y emails reemplazan a los actuales.
    /// El DNI y el CUIT/CUIL se pueden cambiar, siempre que no pertenezcan a otra persona.
    /// </summary>
    public class EmpleadoModificarDto
    {
        [Required(ErrorMessage = "El id de la entidad es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El id de la entidad no es válido.")]
        public int IdEntidad { get; set; }

        [RegularExpression(@"^\d{7,8}$", ErrorMessage = "El DNI debe tener 7 u 8 dígitos.")]
        public string? Dni { get; set; }

        [RegularExpression(@"^\d{11}$", ErrorMessage = "El CUIT/CUIL debe tener 11 dígitos.")]
        public string? CuitCuil { get; set; }

        [RegularExpression(@"^.{3,150}$", ErrorMessage = "El nombre debe tener entre 3 y 150 caracteres.")]
        public string? Nombre { get; set; }

        [RegularExpression(@"^.{3,150}$", ErrorMessage = "El apellido debe tener entre 3 y 150 caracteres.")]
        public string? Apellido { get; set; }

        public string? Sexo { get; set; }
        public DateTime? Nacimiento { get; set; }
        public int? IdCiudad { get; set; }
        public string? Calle { get; set; }
        public int? Altura { get; set; }
        public string? Observaciones { get; set; }

        [TelefonosValidos]
        public List<string> Telefonos { get; set; } = new();

        [EmailsValidos]
        public List<string>? Emails { get; set; }
    }
}
