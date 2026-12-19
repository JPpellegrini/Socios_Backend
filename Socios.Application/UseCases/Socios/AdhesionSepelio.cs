using Socios.Application.Exceptions;
using Socios.Application.UseCases.Cuotas;

namespace Socios.Application.UseCases.Socios
{
    /// <summary>
    /// Regla de adhesión al servicio de sepelio: a partir de los <see cref="EdadLimite"/> años
    /// cumplidos una persona ya no puede adherirse. Se aplica cuando el socio se da de alta
    /// con sepelio y cuando un socio que no lo tenía lo solicita. Quien ya tiene sepelio lo
    /// conserva aunque supere esa edad.
    /// </summary>
    public static class AdhesionSepelio
    {
        /// <summary>Edad límite para adherirse: con 69 años todavía puede; con 70 cumplidos o más, no.</summary>
        public const int EdadLimite = 70;

        public const string SepelioSi = "SI";

        /// <summary>Indica si el valor de sepelio recibido significa "con sepelio".</summary>
        public static bool TieneSepelio(string? sepelio) =>
            string.Equals(sepelio?.Trim(), SepelioSi, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Lanza ReglaNegocioException si la persona no puede adherirse al sepelio a la fecha
        /// 'hoy': por superar la edad máxima o por no tener fecha de nacimiento (sin ella no se
        /// puede verificar la edad). La edad se calcula igual que en la generación de cuotas.
        /// </summary>
        public static void Validar(DateTime? nacimiento, DateTime hoy)
        {
            if (nacimiento is null)
                throw new ReglaNegocioException(
                    "No se puede adherir al sepelio: la persona no tiene fecha de nacimiento cargada para verificar su edad.");

            var edad = TramoSepelio.CalcularEdad(nacimiento.Value, hoy);
            if (edad >= EdadLimite)
                throw new ReglaNegocioException(
                    $"No se puede adherir al sepelio: la persona tiene {edad} años y a partir de los {EdadLimite} años ya no puede adherirse.");
        }
    }
}
