namespace Socios.Application.UseCases.CajaDiaria
{
    /// <summary>
    /// Regla de la fecha de un AJUSTE DIFERENCIA CAJA (decisión del usuario 2026-12-04): es
    /// opcional y puede caer en cualquiera de los últimos 5 días hábiles, CONTANDO HOY como el
    /// primero si es hábil. Días hábiles = lunes a viernes; los feriados NO se descuentan (el
    /// usuario lo pidió así).
    /// Ejemplo: el viernes 04/12 la ventana es 04/12, 03/12, 02/12, 01/12 y 30/11 → la más antigua
    /// es el lunes 30/11. Un sábado o domingo no cuenta: el sábado 05/12 la más antigua es el lunes 30/11.
    /// </summary>
    public static class FechaAjuste
    {
        public const int DiasHabiles = 5;

        /// <summary>La fecha más antigua que admite un ajuste registrado el día <paramref name="hoy"/>.</summary>
        public static DateTime FechaMinima(DateTime hoy)
        {
            var fecha = hoy.Date;
            var restantes = DiasHabiles;

            // Hoy es el primero de los días hábiles de la ventana (si es hábil).
            if (EsHabil(fecha))
                restantes--;

            while (restantes > 0)
            {
                fecha = fecha.AddDays(-1);
                if (EsHabil(fecha))
                    restantes--;
            }

            return fecha;
        }

        private static bool EsHabil(DateTime fecha) =>
            fecha.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
    }
}
