namespace Socios.Application.DTOs
{
    /// <summary>
    /// Opción de un desplegable de usuarios (por ejemplo, el filtro de las auditorías de cuotas).
    /// Incluye el estado porque un usuario dado de baja puede tener cambios registrados.
    /// </summary>
    public class UsuarioOpcionDto
    {
        public int IdUsuario { get; set; }
        public string Usuario { get; set; } = null!;
        public string Estado { get; set; } = null!;
    }
}
