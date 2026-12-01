using System.Globalization;
using System.Text;
using QuestPDF.Infrastructure;

namespace Socios.Infrastructure.Pdf
{
    /// <summary>
    /// Elementos compartidos por los PDF de comprobantes (deuda y pago): licencia de QuestPDF,
    /// fuente, formato argentino, grilla de la hoja y líneas de corte. Así el diseño y la
    /// declaración de licencia viven en un solo lugar.
    /// </summary>
    internal static class PdfComun
    {
        // Lato viene incluida en QuestPDF: el PDF sale igual en Windows y en Linux sin depender
        // de las fuentes instaladas en el servidor (QuestPDF no usa las del sistema por defecto).
        public const string Fuente = "Lato";

        public static readonly CultureInfo CulturaAr = new("es-AR");

        public static readonly string[] Meses =
            { "ENE", "FEB", "MAR", "ABR", "MAY", "JUN", "JUL", "AGO", "SEP", "OCT", "NOV", "DIC" };

        /// <summary>
        /// Declara la licencia de QuestPDF; hay que hacerlo antes de generar el primer documento.
        /// LICENCIA COMMUNITY: es gratuita SOLO si la organización dueña del software factura
        /// menos de USD 1.000.000 al año (ver https://www.questpdf.com/license/). Esta línea es
        /// esa declaración: si deja de cumplirse, hay que comprar una licencia paga y cambiarla.
        /// </summary>
        public static void ConfigurarLicencia()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        /// <summary>"APELLIDO, Nombre" (o solo el que haya).</summary>
        public static string NombreCompleto(string? apellido, string? nombre)
        {
            var ape = (apellido ?? string.Empty).ToUpper(CulturaAr).Trim();
            var nom = (nombre ?? string.Empty).Trim();
            return ape.Length > 0 && nom.Length > 0 ? $"{ape}, {nom}" : ape + nom;
        }

        /// <summary>"Calle Altura (Ciudad)", omitiendo lo que falte.</summary>
        public static string Domicilio(string? calle, int? altura, string? ciudad)
        {
            var direccion = $"{calle} {altura}".Trim();
            return string.IsNullOrWhiteSpace(ciudad) ? direccion : $"{direccion} ({ciudad})".Trim();
        }

        /// <summary>Importe con formato argentino: "$ 1.234,56".</summary>
        public static string Importe(decimal monto) => $"$ {monto.ToString("N2", CulturaAr)}";

        /// <summary>
        /// Arma el SVG (en mm sobre una A4 de 210 × 297) con las líneas punteadas indicadas, para
        /// usar de fondo de la hoja. Cada línea se dibuja como una serie de trazos cortos (en vez de
        /// usar stroke-dasharray, que el motor de QuestPDF no aplica a todas las líneas), así el
        /// punteado se ve siempre igual. Solo líneas horizontales o verticales.
        /// </summary>
        public static string LineasPunteadas(params LineaPunteada[] lineas)
        {
            var svg = new StringBuilder();
            svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 210 297\">");
            svg.Append("<g stroke=\"#888888\" stroke-width=\"0.2\">");

            string N(float valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);

            foreach (var l in lineas)
            {
                var vertical = l.X1 == l.X2;
                var inicio = vertical ? l.Y1 : l.X1;
                var fin = vertical ? l.Y2 : l.X2;

                for (var p = inicio; p < fin; p += l.Trazo + l.Espacio)
                {
                    var q = Math.Min(p + l.Trazo, fin);
                    svg.Append(vertical
                        ? $"<line x1=\"{N(l.X1)}\" y1=\"{N(p)}\" x2=\"{N(l.X1)}\" y2=\"{N(q)}\"/>"
                        : $"<line x1=\"{N(p)}\" y1=\"{N(l.Y1)}\" x2=\"{N(q)}\" y2=\"{N(l.Y1)}\"/>");
                }
            }

            svg.Append("</g></svg>");
            return svg.ToString();
        }
    }

    /// <summary>
    /// Línea punteada horizontal o vertical, en mm sobre la hoja A4: de (X1, Y1) a (X2, Y2),
    /// con trazos de largo <paramref name="Trazo"/> separados por <paramref name="Espacio"/>.
    /// </summary>
    internal readonly record struct LineaPunteada(float X1, float Y1, float X2, float Y2, float Trazo, float Espacio)
    {
        public static LineaPunteada Horizontal(float y, float trazo, float espacio) => new(0, y, 210, y, trazo, espacio);
        public static LineaPunteada Vertical(float x, float trazo, float espacio) => new(x, 0, x, 297, trazo, espacio);
    }
}
