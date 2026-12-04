namespace Socios.Application.DTOs
{
    /// <summary>Resultado del cierre anual (cierre de ejercicio).</summary>
    public class CierreAnualResultadoDto
    {
        public string Mensaje { get; set; } = null!;
        public int IdCierre { get; set; }
        public int AnioPeriodo { get; set; }

        /// <summary>Fecha y hora en que se ejecutó el cierre.</summary>
        public DateTime Fechor { get; set; }
    }
}
