namespace Socios.Application.DTOs
{
    /// <summary>
    /// Fila de la grilla de cierres contables (pantalla Cierres).
    /// </summary>
    public class CierreContableListadoDto
    {
        private static readonly string[] Meses =
        {
            "ENERO", "FEBRERO", "MARZO", "ABRIL", "MAYO", "JUNIO",
            "JULIO", "AGOSTO", "SEPTIEMBRE", "OCTUBRE", "NOVIEMBRE", "DICIEMBRE"
        };

        public int IdCierre { get; set; }

        /// <summary>"MENSUAL" o "ANUAL", tal como está guardado.</summary>
        public string Tipo { get; set; } = null!;

        /// <summary>Mes cerrado (1-12). Null en los cierres anuales.</summary>
        public int? MesPeriodo { get; set; }

        /// <summary>Nombre del mes cerrado (ej. "MARZO"). Null en los cierres anuales o si el mes es inválido.</summary>
        public string? Periodo => MesPeriodo is >= 1 and <= 12 ? Meses[MesPeriodo.Value - 1] : null;

        /// <summary>Año del período cerrado (en el anual, el ejercicio).</summary>
        public int? AnioPeriodo { get; set; }

        /// <summary>Fecha y hora en que se ejecutó el cierre.</summary>
        public DateTime Fechor { get; set; }

        public int IdUsuario { get; set; }

        /// <summary>Nombre del usuario que ejecutó el cierre.</summary>
        public string Usuario { get; set; } = null!;
    }
}
