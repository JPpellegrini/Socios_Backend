namespace Socios.Application.UseCases.CierresContables
{
    /// <summary>Nombres de los meses para los mensajes y resultados de los cierres.</summary>
    public static class Periodo
    {
        private static readonly string[] Meses =
        {
            "ENERO", "FEBRERO", "MARZO", "ABRIL", "MAYO", "JUNIO",
            "JULIO", "AGOSTO", "SEPTIEMBRE", "OCTUBRE", "NOVIEMBRE", "DICIEMBRE"
        };

        /// <summary>"NOVIEMBRE".</summary>
        public static string NombreMes(int mes) => Meses[mes - 1];

        /// <summary>"NOVIEMBRE 2026".</summary>
        public static string Texto(int mes, int anio) => $"{NombreMes(mes)} {anio}";
    }
}
