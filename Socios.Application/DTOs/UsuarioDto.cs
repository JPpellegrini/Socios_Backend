namespace Socios.Application.DTOs
{
    /// <summary>
    /// Datos de un usuario que devuelven el alta, la baja y la modificación. Misma forma que
    /// GET /me. Nunca incluye la contraseña (ni su hash).
    /// </summary>
    public class UsuarioDto
    {
        public int Id_Usuario { get; set; }
        public string UsuarioNombre { get; set; } = null!;
        public string Estado { get; set; } = null!;
        public int Id_Rol { get; set; }
        public string? RolNombre { get; set; }
    }
}
