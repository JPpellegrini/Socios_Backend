namespace Socios.Infrastructure.Pdf
{
    /// <summary>
    /// Datos fijos del Centro que se imprimen en los comprobantes e informes PDF
    /// (encabezado de la institución y leyenda al pie del talonario de cuotas).
    /// Viven en el código a propósito: no se configuran desde el appsettings.
    /// </summary>
    public static class DatosInstitucion
    {
        public const string Institucion = "Centro de Jubilados y Pensionados de Roldán";
        public const string Domicilio = "Independencia 176";
        public const string PersoneriaJuridica = "383";
        public const string Telefono = "496-1270";

        /// <summary>Líneas de la leyenda al pie del comprobante de cuota, en orden.</summary>
        public static readonly IReadOnlyList<string> Leyenda = new[]
        {
            "Sr. asociado mantenga su cuota al día",
            "En caso de atraso en tres meses se le dará de baja en forma automática",
            "de acuerdo a los estatutos en vigencia."
        };
    }
}
