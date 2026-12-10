using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using static Socios.Infrastructure.Pdf.PdfInformeComun;

namespace Socios.Infrastructure.Pdf
{
    /// <summary>
    /// Genera con QuestPDF los informes de auditoría de la configuración de cuotas.
    /// Diseño: A4 vertical; encabezado con la institución, el título, los filtros aplicados y la
    /// cantidad de cambios; tabla del cambio más reciente al más antiguo (el encabezado se repite
    /// en cada hoja), con una columna de variación entre el valor anterior y el nuevo.
    /// </summary>
    public class InformeAuditoriaCuotasPdf : IInformeAuditoriaCuotasPdf
    {
        private const string Todos = "Todos";

        private readonly ComprobanteOpciones _opciones;

        static InformeAuditoriaCuotasPdf() => DeclararLicencia();

        public InformeAuditoriaCuotasPdf(IOptions<ComprobanteOpciones> opciones)
        {
            // Se reutilizan los datos de la institución que ya se imprimen en los comprobantes.
            _opciones = opciones.Value.ConValoresPorDefecto();
        }

        public byte[] GenerarEdadTope(List<AuditoriaEdadTopeDto> registros, AuditoriaEdadTopeFiltroDto filtro, string? usuario)
        {
            var filtros = $"Plan: {Filtro(filtro.Plan)}    Usuario: {Filtro(usuario)}    " +
                          $"Período: {Periodo(filtro.FechaDesde, filtro.FechaHasta)}";

            return Generar(
                "Auditoría de cambios del tope de edad",
                "Rango etario de los planes de sepelio",
                filtros,
                registros.Count,
                x => TablaEdadTope(x, registros));
        }

        public byte[] GenerarImporteCuota(List<AuditoriaImporteCuotaDto> registros, AuditoriaImporteCuotaFiltroDto filtro, string? usuario)
        {
            var filtros = $"Concepto: {Filtro(filtro.Concepto)}    Plan: {Filtro(filtro.Plan)}    Usuario: {Filtro(usuario)}    " +
                          $"Período: {Periodo(filtro.FechaDesde, filtro.FechaHasta)}";

            return Generar(
                "Auditoría de cambios de importe de cuotas",
                "Cuotas de socio y de sepelio",
                filtros,
                registros.Count,
                x => TablaImporteCuota(x, registros));
        }

        private byte[] Generar(string titulo, string subtitulo, string filtros, int cantidad, Action<IContainer> tabla)
        {
            var emision = DateTime.Now;

            return Document.Create(documento =>
                {
                    documento.Page(pagina =>
                    {
                        ConfigurarHoja(pagina, emision, apaisada: false);
                        pagina.Header().Element(x => Encabezado(x, titulo, subtitulo, filtros, cantidad));
                        pagina.Content().PaddingTop(4, Unit.Millimetre).Column(col =>
                        {
                            if (cantidad == 0)
                            {
                                col.Item().PaddingTop(10, Unit.Millimetre).AlignCenter()
                                    .Text("No hay cambios registrados para los filtros indicados.")
                                    .FontSize(11).FontColor(Colors.Grey.Darken2);
                                return;
                            }

                            col.Item().Element(tabla);
                        });
                    });
                })
                .WithMetadata(new DocumentMetadata { Title = titulo })
                .GeneratePdf();
        }

        private void Encabezado(IContainer contenedor, string titulo, string subtitulo, string filtros, int cantidad)
        {
            contenedor.Column(col =>
            {
                Institucion(col, _opciones);
                col.Item().PaddingTop(3, Unit.Millimetre).Text(titulo).Bold().FontSize(15);
                col.Item().Text(subtitulo).FontSize(9).FontColor(Colors.Grey.Darken2);

                col.Item().PaddingTop(3, Unit.Millimetre).Background(Colors.Grey.Lighten4).CornerRadius(2, Unit.Millimetre)
                    .PaddingVertical(2.5f, Unit.Millimetre).PaddingHorizontal(4, Unit.Millimetre).Row(fila =>
                    {
                        fila.RelativeItem(3).Column(c =>
                        {
                            c.Item().Text("FILTROS APLICADOS").FontSize(7).FontColor(Colors.Grey.Darken1).LetterSpacing(0.05f);
                            c.Item().Text(filtros).FontSize(9);
                        });
                        fila.RelativeItem().AlignRight().Column(c =>
                        {
                            c.Item().AlignRight().Text("CAMBIOS").FontSize(7).FontColor(Colors.Grey.Darken1).LetterSpacing(0.05f);
                            c.Item().AlignRight().Text(cantidad.ToString()).Bold().FontSize(14);
                        });
                    });

                col.Item().PaddingTop(2, Unit.Millimetre).LineHorizontal(0.8f).LineColor(Colors.Black);
            });
        }

        private static void TablaEdadTope(IContainer contenedor, List<AuditoriaEdadTopeDto> registros)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(16); // Fecha y hora
                    c.RelativeColumn(20); // Usuario
                    c.RelativeColumn(8);  // Plan
                    c.RelativeColumn(12); // Tope anterior
                    c.RelativeColumn(12); // Tope nuevo
                    c.RelativeColumn(12); // Variación
                });

                tabla.Header(h =>
                {
                    CeldaTitulo(h.Cell()).Text("Fecha y hora");
                    CeldaTitulo(h.Cell()).Text("Usuario");
                    CeldaTitulo(h.Cell()).AlignCenter().Text("Plan");
                    CeldaTitulo(h.Cell()).AlignCenter().Text("Tope anterior");
                    CeldaTitulo(h.Cell()).AlignCenter().Text("Tope nuevo");
                    CeldaTitulo(h.Cell()).AlignCenter().Text("Variación");
                });

                for (var i = 0; i < registros.Count; i++)
                {
                    var r = registros[i];
                    var variacion = r.EdadTopeNueva - r.EdadTopeAnterior;

                    Celda(tabla.Cell(), i).Text(FechaHora(r.FechaHora));
                    Celda(tabla.Cell(), i).Text(Valor(r.Usuario));
                    Celda(tabla.Cell(), i).AlignCenter().Text(Valor(r.Plan));
                    Celda(tabla.Cell(), i).AlignCenter().Text($"{r.EdadTopeAnterior} años");
                    Celda(tabla.Cell(), i).AlignCenter().Text($"{r.EdadTopeNueva} años").Bold();
                    Celda(tabla.Cell(), i).AlignCenter().Text($"{(variacion > 0 ? "+" : "")}{variacion}")
                        .FontColor(ColorVariacion(variacion));
                }
            });
        }

        private static void TablaImporteCuota(IContainer contenedor, List<AuditoriaImporteCuotaDto> registros)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(15); // Fecha y hora
                    c.RelativeColumn(15); // Usuario
                    c.RelativeColumn(10); // Concepto
                    c.RelativeColumn(6);  // Plan
                    c.RelativeColumn(8);  // Tramo
                    c.RelativeColumn(13); // Importe anterior
                    c.RelativeColumn(13); // Importe nuevo
                    c.RelativeColumn(16); // Variación
                });

                tabla.Header(h =>
                {
                    CeldaTitulo(h.Cell()).Text("Fecha y hora");
                    CeldaTitulo(h.Cell()).Text("Usuario");
                    CeldaTitulo(h.Cell()).Text("Concepto");
                    CeldaTitulo(h.Cell()).AlignCenter().Text("Plan");
                    CeldaTitulo(h.Cell()).AlignCenter().Text("Tramo");
                    CeldaTitulo(h.Cell()).AlignRight().Text("Importe anterior");
                    CeldaTitulo(h.Cell()).AlignRight().Text("Importe nuevo");
                    CeldaTitulo(h.Cell()).AlignRight().Text("Variación");
                });

                for (var i = 0; i < registros.Count; i++)
                {
                    var r = registros[i];
                    var diferencia = r.ImporteNuevo - r.ImporteAnterior;

                    Celda(tabla.Cell(), i).Text(FechaHora(r.FechaHora));
                    Celda(tabla.Cell(), i).Text(Valor(r.Usuario));
                    Celda(tabla.Cell(), i).Text(Valor(r.Concepto));
                    Celda(tabla.Cell(), i).AlignCenter().Text(Valor(r.Plan));
                    Celda(tabla.Cell(), i).AlignCenter().Text(Valor(r.Tramo));
                    Celda(tabla.Cell(), i).AlignRight().Text(PdfComun.Importe(r.ImporteAnterior));
                    Celda(tabla.Cell(), i).AlignRight().Text(PdfComun.Importe(r.ImporteNuevo)).Bold();
                    Celda(tabla.Cell(), i).AlignRight().Text(VariacionImporte(r.ImporteAnterior, diferencia))
                        .FontColor(ColorVariacion(diferencia));
                }
            });
        }

        /// <summary>"+$ 500,00 (+11,1 %)"; sin porcentaje si el importe anterior era 0.</summary>
        private static string VariacionImporte(decimal anterior, decimal diferencia)
        {
            var signo = diferencia > 0 ? "+" : diferencia < 0 ? "-" : "";
            var texto = $"{signo}{PdfComun.Importe(Math.Abs(diferencia))}";
            if (anterior == 0)
                return texto;

            var porcentaje = diferencia / anterior * 100m;
            return $"{texto} ({(porcentaje > 0 ? "+" : "")}{porcentaje.ToString("0.#", CulturaAr)} %)";
        }

        /// <summary>Verde si sube, rojo si baja.</summary>
        private static string ColorVariacion(decimal variacion) =>
            variacion > 0 ? Colors.Green.Darken2 : variacion < 0 ? Colors.Red.Darken2 : Colors.Grey.Darken2;

        private static string FechaHora(DateTime fecha) => fecha.ToString("dd/MM/yyyy HH:mm", CulturaAr);

        private static string Filtro(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? Todos : valor.Trim().ToUpper(CulturaAr);

        private static string Periodo(DateTime? desde, DateTime? hasta) => (desde, hasta) switch
        {
            (null, null) => "Sin límite de fechas",
            (not null, null) => $"Desde {Fecha(desde)}",
            (null, not null) => $"Hasta {Fecha(hasta)}",
            _ => $"{Fecha(desde)} al {Fecha(hasta)}"
        };
    }
}
