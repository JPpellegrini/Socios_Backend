using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;

namespace Socios.Infrastructure.Pdf
{
    /// <summary>
    /// Genera el PDF de comprobantes de cuotas adeudadas con QuestPDF, en formato de talonario
    /// con troquel: hojas A4 con 3 comprobantes (uno por fila, del ancho de la hoja). Cada uno
    /// tiene, a la izquierda, el TALÓN de control y, a la derecha, el RECIBO, separados por la
    /// línea de troquel. El cobrador le entrega el recibo al socio cuando cobra y devuelve el
    /// talón al Centro: así se controla qué volvió pagado y qué no. Talón y recibo llevan el
    /// mismo número de comprobante (el Id de la cuota).
    /// </summary>
    public class ComprobanteCuotaPdf : IComprobanteCuotaPdf
    {
        private const int PorHoja = 3;

        // Ancho del talón, en mm: la línea de troquel va en ese x, en todas las filas.
        private const float AnchoTalon = 55;

        // Fondo de la hoja: trazos largos entre comprobantes (corte) y puntos cortos en el troquel
        // (separa talón y recibo), para que no se confundan al cortar.
        private static readonly string LineasDeHoja = PdfComun.LineasPunteadas(
            LineaPunteada.Horizontal(99, trazo: 2, espacio: 1.5f),
            LineaPunteada.Horizontal(198, trazo: 2, espacio: 1.5f),
            LineaPunteada.Vertical(AnchoTalon, trazo: 0.6f, espacio: 0.9f));

        private readonly ComprobanteOpciones _opciones;

        static ComprobanteCuotaPdf()
        {
            // La licencia de QuestPDF se declara en un solo lugar (ver PdfComun).
            PdfComun.ConfigurarLicencia();
        }

        public ComprobanteCuotaPdf(IOptions<ComprobanteOpciones> opciones)
        {
            // Lo que no venga en el appsettings toma los datos del Centro.
            _opciones = opciones.Value.ConValoresPorDefecto();
        }

        public byte[] Generar(IReadOnlyList<CuotaComprobanteDto> comprobantes)
        {
            var hojas = comprobantes.Chunk(PorHoja).ToList();

            return Document.Create(documento =>
                {
                    foreach (var hoja in hojas)
                        documento.Page(pagina => DibujarHoja(pagina, hoja));
                })
                .WithMetadata(new DocumentMetadata { Title = "Comprobantes de cuotas adeudadas" })
                .GeneratePdf();
        }

        private void DibujarHoja(PageDescriptor pagina, CuotaComprobanteDto[] hoja)
        {
            pagina.Size(PageSizes.A4);
            pagina.Margin(0);
            pagina.DefaultTextStyle(estilo => estilo.FontFamily(PdfComun.Fuente).FontSize(9));
            pagina.Background().Svg(LineasDeHoja).FitArea();

            // Alto de cada fila: un tercio de la hoja (con un margen mínimo por redondeo).
            var altoFila = PageSizes.A4.Height / PorHoja - 0.01f;

            pagina.Content().Column(columna =>
            {
                foreach (var comprobante in hoja)
                {
                    columna.Item().Height(altoFila).Row(fila =>
                    {
                        fila.ConstantItem(AnchoTalon, Unit.Millimetre).Element(x => DibujarTalon(x, comprobante));
                        fila.RelativeItem().Element(x => DibujarRecibo(x, comprobante));
                    });
                }
            });
        }

        /// <summary>
        /// Talón de control: lo que el cobrador devuelve al Centro. Tiene que alcanzar por sí solo
        /// para identificar la cuota (número de comprobante, socio, período, importe) y deja lugar
        /// para la fecha de cobro y la firma del cobrador.
        /// </summary>
        private static void DibujarTalon(IContainer celda, CuotaComprobanteDto c)
        {
            celda
                .PaddingVertical(5, Unit.Millimetre).PaddingLeft(5, Unit.Millimetre).PaddingRight(4, Unit.Millimetre)
                .Border(0.8f).BorderColor(Colors.Black).CornerRadius(3, Unit.Millimetre)
                .Padding(3, Unit.Millimetre)
                .Column(col =>
                {
                    col.Item().Text("TALÓN DE CONTROL").Bold().FontSize(8.5f);
                    col.Item().Text("Devolver al Centro").FontSize(7).FontColor(Colors.Grey.Darken2);

                    col.Item().PaddingTop(2.5f, Unit.Millimetre).Text("Comprobante N°").FontSize(7);
                    col.Item().Text(c.IdCuota.ToString()).Bold().FontSize(13);

                    col.Item().PaddingTop(1.5f, Unit.Millimetre).Text($"Socio: {c.IdSocio:D5}").FontSize(8);
                    col.Item().Text(PdfComun.NombreCompleto(c.Apellido, c.Nombre)).Bold().FontSize(8).ClampLines(2);

                    col.Item().PaddingTop(1.5f, Unit.Millimetre).Text($"{c.Concepto} {PdfComun.Meses[c.Mes - 1]} {c.Anio}").FontSize(8);
                    col.Item().Text($"Vence: {c.FechaVencimiento.ToString("dd/MM/yyyy", PdfComun.CulturaAr)}").FontSize(8);
                    col.Item().PaddingTop(1, Unit.Millimetre).Text(PdfComun.Importe(c.Monto)).Bold().FontSize(11).ClampLines(1);

                    // Datos que completa el cobrador a mano, contra el borde inferior del talón.
                    col.Item().ExtendVertical().AlignBottom().Column(firma =>
                    {
                        firma.Item().LineHorizontal(0.5f);
                        firma.Item().Text("Fecha de cobro").FontSize(6.5f).FontColor(Colors.Grey.Darken2);
                        firma.Item().PaddingTop(5, Unit.Millimetre).LineHorizontal(0.5f);
                        firma.Item().Text("Firma del cobrador").FontSize(6.5f).FontColor(Colors.Grey.Darken2);
                    });
                });
        }

        /// <summary>Recibo: lo que el cobrador le entrega al socio. Mismo contenido que el comprobante del sistema viejo.</summary>
        private void DibujarRecibo(IContainer celda, CuotaComprobanteDto c)
        {
            var nicho = c.Nicho is null ? "NO NICHO" : $"NICHO: {c.Nicho}";
            var plan = $"Plan: {(string.IsNullOrWhiteSpace(c.Plan) ? "-" : c.Plan)}";
            var vence = $"Vence: {c.FechaVencimiento.ToString("dd/MM/yyyy", PdfComun.CulturaAr)}";
            var datosInstitucion = $"{_opciones.Domicilio}    Pers. Jurídica {_opciones.PersoneriaJuridica}    Tel.: {_opciones.Telefono}";

            celda
                .PaddingVertical(5, Unit.Millimetre).PaddingLeft(4, Unit.Millimetre).PaddingRight(5, Unit.Millimetre)
                .Border(0.8f).BorderColor(Colors.Black).CornerRadius(4, Unit.Millimetre)
                .Padding(4, Unit.Millimetre)
                .Column(col =>
                {
                    // Encabezado de la institución. Los textos que pueden ser largos van en una
                    // altura fija con ScaleToFit: si no entran en una línea, se achican.
                    col.Item().Height(5, Unit.Millimetre).ScaleToFit()
                        .Text(_opciones.Institucion).Bold().FontSize(10.5f);
                    col.Item().Height(4, Unit.Millimetre).ScaleToFit()
                        .Text(datosInstitucion).FontSize(8);

                    // Datos de la cuota: columna izquierda (socio, período, concepto) y derecha.
                    col.Item().PaddingTop(2.5f, Unit.Millimetre).Element(x => FilaDatos(x, "Socio :", c.IdSocio.ToString("D5"), nicho));
                    col.Item().PaddingTop(1, Unit.Millimetre).Element(x => FilaDatos(x, "Cuota :", $"{PdfComun.Meses[c.Mes - 1]} {c.Anio}", plan));
                    col.Item().PaddingTop(1, Unit.Millimetre).Element(x => FilaDatos(x, "Concepto :", c.Concepto, vence));

                    // Socio: "APELLIDO, Nombre" y domicilio.
                    col.Item().PaddingTop(3, Unit.Millimetre).Height(6, Unit.Millimetre).ScaleToFit()
                        .Text(PdfComun.NombreCompleto(c.Apellido, c.Nombre)).Bold().FontSize(12);
                    col.Item().Height(4.5f, Unit.Millimetre).ScaleToFit()
                        .Text(PdfComun.Domicilio(c.Calle, c.Altura, c.Ciudad)).FontSize(8.5f);

                    // Importe adeudado, en su recuadro.
                    col.Item().PaddingTop(2, Unit.Millimetre).Height(13, Unit.Millimetre)
                        .Border(0.8f).BorderColor(Colors.Black).CornerRadius(3, Unit.Millimetre)
                        .PaddingHorizontal(3, Unit.Millimetre).AlignMiddle().AlignRight()
                        .Text(PdfComun.Importe(c.Monto)).Bold().FontSize(18);

                    // Pie: ocupa el espacio que queda y se alinea abajo, así la leyenda y el número
                    // de comprobante quedan contra el borde inferior DENTRO del mismo comprobante.
                    // (Un elemento vacío que se estire ANTES del pie lo empujaría a la hoja siguiente.)
                    col.Item().ExtendVertical().AlignBottom().Column(pie =>
                    {
                        foreach (var linea in _opciones.Leyenda)
                            pie.Item().Text(linea).FontSize(7).ClampLines(1);

                        pie.Item().PaddingTop(1, Unit.Millimetre).Row(fila =>
                        {
                            fila.RelativeItem().Text($"Comprobante N° {c.IdCuota}").FontSize(7);
                            fila.RelativeItem().AlignRight()
                                .Text((c.Apellido ?? string.Empty).ToUpper(PdfComun.CulturaAr)).Bold().FontSize(8).ClampLines(1);
                        });
                    });
                });
        }

        /// <summary>
        /// Una línea de datos: a la izquierda la etiqueta (normal) y el valor (negrita), a la
        /// derecha un dato complementario. Si algo no entra, se recorta con "…".
        /// </summary>
        private static void FilaDatos(IContainer contenedor, string etiqueta, string valor, string derecha)
        {
            contenedor.Row(fila =>
            {
                fila.RelativeItem(58).Row(izquierda =>
                {
                    izquierda.ConstantItem(17, Unit.Millimetre).Text(etiqueta);
                    izquierda.RelativeItem().Text(valor).Bold().FontSize(9.5f).ClampLines(1);
                });
                fila.RelativeItem(42).Text(derecha).ClampLines(1);
            });
        }
    }
}
