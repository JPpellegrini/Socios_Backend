using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Socios.Application.Utilidades
{
    /// <summary>
    /// Comparación de textos para búsquedas, sin distinguir mayúsculas ni tildes.
    /// La base no ignora tildes sin la extensión unaccent; por eso, en catálogos chicos
    /// (prestaciones, colaboradores), el filtro de texto se aplica en memoria con esta clase.
    /// </summary>
    public static class TextoBusqueda
    {
        /// <summary>
        /// Texto sin tildes, en mayúsculas y con espacios normalizados. La Ñ queda como N, de modo
        /// que "PENA" encuentra "PEÑA" (y al revés).
        /// </summary>
        public static string ClaveComparacion(string texto)
        {
            var descompuesto = Regex.Replace(texto.Trim(), @"\s+", " ").ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sinTildes = new StringBuilder(descompuesto.Length);
            foreach (var c in descompuesto)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sinTildes.Append(c);
            return sinTildes.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>
        /// True si <paramref name="valor"/> contiene todas las palabras buscadas (ya pasadas por
        /// <see cref="ClaveComparacion"/>), en cualquier orden. Sin palabras, no coincide.
        /// </summary>
        public static bool ContieneTodas(string valor, IReadOnlyCollection<string> palabrasBuscadas)
        {
            if (palabrasBuscadas.Count == 0)
                return false;

            var clave = ClaveComparacion(valor);
            return palabrasBuscadas.All(clave.Contains);
        }
    }
}
