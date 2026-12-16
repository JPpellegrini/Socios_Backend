namespace Socios.Application.DTOs
{
    /// <summary>Un socio activo que adeuda el mínimo de meses para la baja por morosidad.</summary>
    public class SocioMorosoDto
    {
        public int IdSocio { get; set; }
        public int IdEntidad { get; set; }
        public string? Apellido { get; set; }
        public string? Nombre { get; set; }
        public string? Dni { get; set; }

        /// <summary>Meses con alguna cuota de socio o de sepelio vencida e impaga.</summary>
        public int MesesAdeudados { get; set; }

        /// <summary>Período adeudado más antiguo (mes y año).</summary>
        public int MesDesde { get; set; }
        public int AnioDesde { get; set; }
    }

    /// <summary>
    /// Socios que hoy serían dados de baja por morosidad (vista previa del proceso). No modifica nada.
    /// </summary>
    public class SociosMorososDto
    {
        public DateTime FechaCalculo { get; set; }

        /// <summary>Meses adeudados a partir de los cuales se da de baja al socio.</summary>
        public int MesesParaBaja { get; set; }

        public List<SocioMorosoDto> Socios { get; set; } = new();
        public int Cantidad => Socios.Count;
    }

    /// <summary>Resultado del proceso de baja por morosidad.</summary>
    public class BajaMorosidadResultadoDto
    {
        public string Mensaje { get; set; } = null!;
        public DateTime FechaBaja { get; set; }
        public List<SocioMorosoDto> SociosDadosDeBaja { get; set; } = new();
        public int Cantidad => SociosDadosDeBaja.Count;
    }
}
