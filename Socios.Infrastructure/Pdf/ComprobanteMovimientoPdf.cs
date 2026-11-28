using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;

namespace Socios.Infrastructure.Pdf
{
    /// <summary>
    /// Genera el PDF del comprobante de un movimiento de la pantalla "Movimiento" (una hoja A4,
    /// mismo estilo que el comprobante de pago). Cambia según el caso:
    ///   - INGRESO (colaboración, alquiler): recibo para quien paga, firmado por quien cobró.
    ///   - EGRESO (pago a proveedor o empleado): constancia de pago, firmada por quien lo recibe
    ///     y por quien lo entrega.
    ///   - AJUSTE de diferencia: comprobante interno del faltante o sobrante, firmado por quien lo
    ///     registró y por quien lo controla.
    /// NO es válido como factura.
    /// </summary>
    public class ComprobanteMovimientoPdf : IComprobanteMovimientoPdf
    {
        private const string MotivoAjuste = "AJUSTE DIFERENCIA CAJA";
        private const string TipoEgreso = "EGRESO";

        private static readonly string GrisSuave = Colors.Grey.Lighten3;
        private static readonly string GrisTexto = Colors.Grey.Darken2;

        private readonly ComprobanteOpciones _opciones;

        static ComprobanteMovimientoPdf()
        {
            // La licencia de QuestPDF se declara en un solo lugar (ver PdfComun).
            PdfComun.ConfigurarLicencia();
        }

        public ComprobanteMovimientoPdf(IOptions<ComprobanteOpciones> opciones)
        {
            // Lo que no venga en el appsettings toma los datos del Centro.
            _opciones = opciones.Value.ConValoresPorDefecto();
        }

        public byte[] Generar(ComprobanteMovimientoDto comprobante)
        {
            var titulo = Titulo(comprobante);

            return Document.Create(documento => documento.Page(pagina =>
                {
                    pagina.Size(PageSizes.A4);
                    pagina.Margin(18, Unit.Millimetre);
                    pagina.DefaultTextStyle(estilo => estilo.FontFamily(PdfComun.Fuente).FontSize(10));

                    pagina.Header().Element(x => Encabezado(x, comprobante, titulo));
                    pagina.Content().PaddingTop(6, Unit.Millimetre).Element(x => Cuerpo(x, comprobante));
                    pagina.Footer().AlignCenter()
                        .Text("Documento no válido como factura. Emitido por el sistema de gestión de socios.")
                        .FontSize(8).FontColor(GrisTexto);
                }))
                .WithMetadata(new DocumentMetadata { Title = $"{Capitalizar(titulo)} N° {comprobante.IdMovimiento:D8}" })
                .GeneratePdf();
        }

        private static bool EsAjuste(ComprobanteMovimientoDto c) => c.Motivo == MotivoAjuste;
        private static bool EsEgreso(ComprobanteMovimientoDto c) => c.Tipo == TipoEgreso;

        private static string Titulo(ComprobanteMovimientoDto c) =>
            EsAjuste(c) ? "COMPROBANTE DE AJUSTE"
            : EsEgreso(c) ? "COMPROBANTE DE EGRESO"
            : "COMPROBANTE DE INGRESO";

        /// <summary>Institución a la izquierda; número, fecha y hora en un recuadro a la derecha.</summary>
        private void Encabezado(IContainer contenedor, ComprobanteMovimientoDto c, string titulo)
        {
            contenedor.Column(col =>
            {
                col.Item().Row(fila =>
                {
                    fila.RelativeItem().PaddingRight(6, Unit.Millimetre).Column(inst =>
                    {
                        // En una sola línea: si el nombre no entra, se achica en vez de partirse.
                        inst.Item().Height(7, Unit.Millimetre).ScaleToFit()
                            .Text(_opciones.Institucion).Bold().FontSize(15);
                        inst.Item().PaddingTop(1, Unit.Millimetre).Text(_opciones.Domicilio);
                        inst.Item().Text($"Personería Jurídica N° {_opciones.PersoneriaJuridica}");
                        inst.Item().Text($"Tel.: {_opciones.Telefono}");
                    });

                    fila.ConstantItem(68, Unit.Millimetre).Border(1).Padding(3, Unit.Millimetre).Column(caja =>
                    {
                        caja.Item().AlignCenter().Text(titulo).Bold().FontSize(11);
                        caja.Item().AlignCenter().Text($"N° {c.IdMovimiento:D8}").Bold().FontSize(14);
                        caja.Item().PaddingTop(1, Unit.Millimetre).AlignCenter()
                            .Text($"Fecha: {c.FechaHora.ToString("dd/MM/yyyy", PdfComun.CulturaAr)}   Hora: {c.FechaHora.ToString("HH:mm", PdfComun.CulturaAr)}");
                    });
                });

                col.Item().PaddingTop(4, Unit.Millimetre).LineHorizontal(1);
                col.Item().PaddingTop(2, Unit.Millimetre).AlignCenter()
                    .Text(EsAjuste(c) ? "MOVIMIENTO INTERNO DE CAJA" : "DOCUMENTO NO VÁLIDO COMO FACTURA").Bold().FontSize(10);
            });
        }

        private static void Cuerpo(IContainer contenedor, ComprobanteMovimientoDto c)
        {
            var nombre = NombreEntidad(c);
            var importe = PdfComun.Importe(c.Importe);
            var importeEnLetras = NumeroEnLetras.Importe(c.Importe).ToUpper(PdfComun.CulturaAr);

            contenedor.Column(col =>
            {
                col.Spacing(6, Unit.Millimetre);

                // Datos de quien paga o cobra (en el ajuste es el propio Centro: no se repite).
                if (!EsAjuste(c))
                {
                    col.Item().Column(entidad =>
                    {
                        entidad.Item().Element(TituloSeccion).Text(EsEgreso(c) ? "DATOS DE QUIEN RECIBE EL PAGO" : "DATOS DE QUIEN PAGA").Bold();
                        entidad.Item().PaddingTop(2, Unit.Millimetre).Element(x => Dato(x, "Nombre", nombre));
                        entidad.Item().Element(x => Dato(x, "Documento", Documento(c)));
                        entidad.Item().Element(x => Dato(x, "Domicilio", Valor(PdfComun.Domicilio(c.Calle, c.Altura, c.Ciudad))));
                    });
                }

                // Texto con el importe en letras (evita adulteraciones del número).
                col.Item().Text(texto =>
                {
                    if (EsAjuste(c))
                    {
                        texto.Span($"Se registra un {(EsEgreso(c) ? "faltante" : "sobrante")} de dinero por la suma de ");
                        texto.Span($"PESOS {importeEnLetras}").Bold();
                        texto.Span($" ({importe}) en la cuenta {Capitalizar(c.Cuenta)}.");
                    }
                    else
                    {
                        texto.Span(EsEgreso(c) ? "Entregamos a " : "Recibimos de ");
                        texto.Span(nombre).Bold();
                        texto.Span(" la suma de ");
                        texto.Span($"PESOS {importeEnLetras}").Bold();
                        texto.Span($" ({importe}) en concepto de:");
                    }
                });

                // Detalle.
                col.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(columnas =>
                    {
                        columnas.RelativeColumn(4);
                        columnas.RelativeColumn(4);
                        columnas.RelativeColumn(3);
                    });

                    tabla.Header(encabezado =>
                    {
                        encabezado.Cell().Element(CeldaEncabezado).Text("Motivo").Bold();
                        encabezado.Cell().Element(CeldaEncabezado).Text("Prestación").Bold();
                        encabezado.Cell().Element(CeldaEncabezado).AlignRight().Text("Importe").Bold();
                    });

                    tabla.Cell().Element(Celda).Text(Oracion(c.Motivo));
                    tabla.Cell().Element(Celda).Text(c.Prestacion is null ? "-" : Capitalizar(c.Prestacion));
                    tabla.Cell().Element(Celda).AlignRight().Text(importe);

                    tabla.Cell().ColumnSpan(2).Element(CeldaTotal).AlignRight().Text("TOTAL").Bold();
                    tabla.Cell().Element(CeldaTotal).AlignRight().Text(importe).Bold().FontSize(12);
                });

                // Observación y forma de pago.
                col.Item().Column(detalle =>
                {
                    detalle.Item().Element(TituloSeccion).Text("DETALLE").Bold();
                    detalle.Item().PaddingTop(2, Unit.Millimetre).Element(x => Dato(x, "Observación", Valor(c.Observacion)));
                    detalle.Item().Element(x => Dato(x, "Medio", Capitalizar(c.MetodoPago)));
                    if (c.Cuenta != c.MetodoPago)
                        detalle.Item().Element(x => Dato(x, "Cuenta", Capitalizar(c.Cuenta)));
                });

                col.Item().PaddingTop(4, Unit.Millimetre).Column(registro =>
                {
                    registro.Item().Text($"Registró: {c.Cajero}");
                    registro.Item().Text($"Caja N° {c.NroCaja}");
                });

                // Firmas según el caso.
                col.Item().PaddingTop(16, Unit.Millimetre).Row(fila =>
                {
                    if (EsAjuste(c))
                    {
                        fila.RelativeItem().Element(x => Firma(x, "Firma de quien registró"));
                        fila.ConstantItem(20, Unit.Millimetre);
                        fila.RelativeItem().Element(x => Firma(x, "Firma de quien controló"));
                    }
                    else if (EsEgreso(c))
                    {
                        fila.RelativeItem().Element(x => Firma(x, "Firma y aclaración de quien recibe el pago"));
                        fila.ConstantItem(20, Unit.Millimetre);
                        fila.RelativeItem().Element(x => Firma(x, "Firma de quien entrega"));
                    }
                    else
                    {
                        fila.RelativeItem();
                        fila.ConstantItem(70, Unit.Millimetre).Element(x => Firma(x, "Firma y aclaración de quien recibió"));
                    }
                });
            });
        }

        /// <summary>Razón social si tiene; si no, "APELLIDO, Nombre".</summary>
        private static string NombreEntidad(ComprobanteMovimientoDto c) =>
            !string.IsNullOrWhiteSpace(c.RazonSocial)
                ? c.RazonSocial.Trim()
                : Valor(PdfComun.NombreCompleto(c.Apellido, c.Nombre));

        /// <summary>"DNI 12345678" o "CUIT 30123456789" (lo que tenga).</summary>
        private static string Documento(ComprobanteMovimientoDto c) =>
            !string.IsNullOrWhiteSpace(c.Dni) ? $"DNI {c.Dni}"
            : !string.IsNullOrWhiteSpace(c.CuitCuil) ? $"CUIT/CUIL {c.CuitCuil}"
            : "-";

        private static void Firma(IContainer contenedor, string leyenda)
        {
            contenedor.Column(firma =>
            {
                firma.Item().LineHorizontal(0.8f);
                firma.Item().PaddingTop(1, Unit.Millimetre).AlignCenter().Text(leyenda).FontSize(9);
            });
        }

        /// <summary>Fila de datos: etiqueta a la izquierda, valor en negrita.</summary>
        private static void Dato(IContainer contenedor, string etiqueta, string valor)
        {
            contenedor.PaddingVertical(0.8f, Unit.Millimetre).Row(fila =>
            {
                fila.ConstantItem(40, Unit.Millimetre).Text($"{etiqueta}:").FontColor(GrisTexto);
                fila.RelativeItem().Text(valor).Bold();
            });
        }

        private static IContainer TituloSeccion(IContainer contenedor) =>
            contenedor.Background(GrisSuave).PaddingVertical(1.5f, Unit.Millimetre).PaddingHorizontal(2, Unit.Millimetre);

        private static IContainer CeldaEncabezado(IContainer contenedor) =>
            contenedor.Background(GrisSuave).BorderBottom(1).Padding(2, Unit.Millimetre);

        private static IContainer Celda(IContainer contenedor) =>
            contenedor.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(2, Unit.Millimetre);

        private static IContainer CeldaTotal(IContainer contenedor) =>
            contenedor.Padding(2, Unit.Millimetre);

        /// <summary>"PAGO A PROVEEDOR" → "Pago A Proveedor".</summary>
        private static string Capitalizar(string texto) =>
            PdfComun.CulturaAr.TextInfo.ToTitleCase(texto.ToLower(PdfComun.CulturaAr));

        /// <summary>"PAGO A PROVEEDOR" → "Pago a proveedor".</summary>
        private static string Oracion(string texto)
        {
            var minusculas = texto.ToLower(PdfComun.CulturaAr);
            return minusculas.Length == 0
                ? minusculas
                : char.ToUpper(minusculas[0], PdfComun.CulturaAr) + minusculas[1..];
        }

        private static string Valor(string? texto) => string.IsNullOrWhiteSpace(texto) ? "-" : texto;
    }
}
