using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Socios.Api.Authentication
{
    /// <summary>
    /// Nombres de los roles tal como están en la tabla roles (columna RolNombre).
    /// El BasicAuthenticationHandler los carga en el claim Role.
    /// </summary>
    public static class RolesUsuario
    {
        public const string Administrativo = "ADMINISTRATIVO";
        public const string Consultor = "CONSULTOR";
    }

    /// <summary>
    /// Políticas de acceso por rol.
    /// - SoloAdministrativo: todo el sistema salvo informes. Es también la política por
    ///   defecto (FallbackPolicy) para cualquier endpoint que no declare otra.
    /// - Informes: la sección de informes, accesible para ADMINISTRATIVO y CONSULTOR.
    /// - Autenticado: cualquier usuario válido, sin importar el rol (por ejemplo, /me).
    /// </summary>
    public static class Politicas
    {
        public const string SoloAdministrativo = "SoloAdministrativo";
        public const string Informes = "Informes";
        public const string Autenticado = "Autenticado";

        public static void Configurar(AuthorizationOptions opciones)
        {
            var soloAdministrativo = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireRole(RolesUsuario.Administrativo)
                .Build();

            opciones.AddPolicy(SoloAdministrativo, soloAdministrativo);
            opciones.AddPolicy(Informes, p => p
                .RequireAuthenticatedUser()
                .RequireRole(RolesUsuario.Administrativo, RolesUsuario.Consultor));
            opciones.AddPolicy(Autenticado, p => p.RequireAuthenticatedUser());

            // Red de seguridad: un controlador nuevo que se olvide de declarar [Authorize]
            // queda restringido al rol ADMINISTRATIVO en lugar de quedar abierto.
            opciones.FallbackPolicy = soloAdministrativo;
        }
    }

    /// <summary>
    /// Devuelve el 403 con el mismo formato {mensaje} que usa el resto de la API,
    /// para que el frontend pueda mostrar el motivo. El 401 queda sin cambios.
    /// </summary>
    public class RespuestaAutorizacionHandler : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _porDefecto = new();

        public async Task HandleAsync(RequestDelegate next, HttpContext context,
            AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
        {
            if (authorizeResult.Forbidden)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    mensaje = "Su usuario no tiene permiso para acceder a esta sección."
                });
                return;
            }

            await _porDefecto.HandleAsync(next, context, policy, authorizeResult);
        }
    }
}
