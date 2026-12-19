namespace Socios.Application.DTOs
{
    /// <summary>
    /// Datos de un codeudor para cargar el formulario de modificación (GET /codeudores/{idEntidad}).
    /// Los nombres de los campos coinciden con los de <see cref="CodeudorModificarDto"/>.
    /// </summary>
    public class CodeudorDetalleDto
    {
        public int IdEntidad { get; set; }
        public string? Dni { get; set; }
        public string? Nombre { get; set; }
        public string? Apellido { get; set; }
        public DateTime? FechaNacimiento { get; set; }
        public string? Sexo { get; set; }
        public int IdCiudad { get; set; }
        public string? Ciudad { get; set; }   // nombre, para mostrar
        public string? Calle { get; set; }
        public int? Altura { get; set; }
        public string? Observaciones { get; set; }
        public List<string> Telefonos { get; set; } = new();
        public List<string> Emails { get; set; } = new();

        /// <summary>Socios a los que avala (apellido y nombre), para avisar a quiénes afecta el cambio.</summary>
        public List<CodeudorSocioAvaladoDto> SociosAvalados { get; set; } = new();
    }

    /// <summary>Socio avalado por un codeudor.</summary>
    public class CodeudorSocioAvaladoDto
    {
        public int IdSocio { get; set; }
        public int IdEntidad { get; set; }
        public string? Nombre { get; set; }
        public string? Apellido { get; set; }
    }
}
