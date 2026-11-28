namespace Socios.Application.DTOs
{
    /// <summary>Socio que cambiaría de tramo de sepelio con el cambio simulado.</summary>
    public class SocioCambioTramoDto
    {
        public int IdSocio { get; set; }
        public int Edad { get; set; }
        /// <summary>"HASTA" o "MAS DE".</summary>
        public string TramoActual { get; set; } = null!;
        public string TramoNuevo { get; set; } = null!;
    }

    /// <summary>
    /// Impacto de un cambio en la cuota de sepelio de un plan (tope de edad y/o importes), calculado
    /// sobre los socios ACTIVOS con sepelio de ese plan, a la fecha de hoy y con las mismas reglas
    /// que la generación de cuotas. No modifica nada.
    /// </summary>
    public class SimulacionSepelioDto
    {
        public string Plan { get; set; } = null!;

        public int TopeActual { get; set; }
        public int TopeNuevo { get; set; }

        public decimal ImporteHastaActual { get; set; }
        public decimal ImporteHastaNuevo { get; set; }
        public decimal ImporteMasDeActual { get; set; }
        public decimal ImporteMasDeNuevo { get; set; }

        /// <summary>Socios activos con sepelio de este plan y con fecha de nacimiento (los que generan cuota).</summary>
        public int SociosDelPlan { get; set; }

        /// <summary>
        /// Socios activos con sepelio de este plan SIN fecha de nacimiento: la generación no les
        /// crea la cuota de sepelio (inconsistencia de datos), así que no entran en la simulación.
        /// </summary>
        public int SociosSinNacimiento { get; set; }

        public int SociosHastaActual { get; set; }
        public int SociosMasDeActual { get; set; }
        public int SociosHastaNuevo { get; set; }
        public int SociosMasDeNuevo { get; set; }

        /// <summary>Socios que pasarían del tramo "hasta" al "más de" (por bajar el tope).</summary>
        public int PasanAMasDe => CambiosDeTramo.Count(c => c.TramoNuevo == TramoMasDe);
        /// <summary>Socios que pasarían del tramo "más de" al "hasta" (por subir el tope).</summary>
        public int PasanAHasta => CambiosDeTramo.Count(c => c.TramoNuevo == TramoHasta);

        public List<SocioCambioTramoDto> CambiosDeTramo { get; set; } = new();

        /// <summary>Recaudación mensual estimada de la cuota de sepelio de este plan, hoy.</summary>
        public decimal RecaudacionMensualActual { get; set; }
        /// <summary>Recaudación mensual estimada con el cambio.</summary>
        public decimal RecaudacionMensualNueva { get; set; }
        public decimal DiferenciaMensual => RecaudacionMensualNueva - RecaudacionMensualActual;

        /// <summary>
        /// Aclaración para mostrar junto a la simulación: el cambio aplica a las cuotas que se
        /// generen después (no modifica las ya generadas) y la edad se calcula a hoy.
        /// </summary>
        public string Aclaracion { get; set; } =
            "Estimación a la fecha de hoy. El cambio se aplica a las cuotas que se generen después de guardarlo; " +
            "las cuotas ya generadas no cambian. La edad de cada socio se vuelve a calcular en cada generación.";

        public const string TramoHasta = "HASTA";
        public const string TramoMasDe = "MAS DE";
    }
}
