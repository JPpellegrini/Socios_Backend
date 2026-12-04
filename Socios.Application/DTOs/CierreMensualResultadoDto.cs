namespace Socios.Application.DTOs
{
    /// <summary>Resultado del cierre de mes.</summary>
    public class CierreMensualResultadoDto
    {
        public string Mensaje { get; set; } = null!;
        public int IdCierre { get; set; }
        public int MesPeriodo { get; set; }

        /// <summary>Nombre del mes cerrado (ej. "NOVIEMBRE").</summary>
        public string Periodo { get; set; } = null!;

        public int AnioPeriodo { get; set; }

        /// <summary>Fecha y hora en que se ejecutó el cierre.</summary>
        public DateTime Fechor { get; set; }
    }
}
