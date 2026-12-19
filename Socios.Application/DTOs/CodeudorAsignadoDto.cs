using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>Codeudor asignado a un socio (GET /codeudores/socio/{idSocio}).</summary>
    public class CodeudorAsignadoDto
    {
        public int IdEntidad { get; set; }
        public string? Dni { get; set; }
        public string? Nombre { get; set; }
        public string? Apellido { get; set; }
    }

    /// <summary>
    /// Nueva lista de codeudores de un socio (PUT /codeudores/socio/{idSocio}): reemplaza a la actual.
    /// Se envían los Id de entidad de todos los codeudores que debe tener el socio, al menos uno.
    /// </summary>
    public class CodeudoresSocioModificarDto
    {
        [Required(ErrorMessage = "Debe indicar los codeudores del socio.")]
        public List<int> Codeudores { get; set; } = new();
    }
}
