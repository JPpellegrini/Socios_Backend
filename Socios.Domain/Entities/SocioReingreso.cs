namespace Socios.Domain.Entities
{
    /// <summary>
    /// Reingreso de un socio dado de baja por morosidad. Un socio puede reingresar UNA sola vez
    /// (índice único por entidad). Guarda la modalidad, que define cómo sigue el socio:
    ///   - CONTINUIDAD: reingresó antes de los 6 meses de la baja pagando toda la deuda (incluidos
    ///     los meses de inactividad): conserva su antigüedad y beneficios, incluido el sepelio.
    ///   - NUEVO: reingresó a los 6 meses o más: arranca como un socio nuevo (deuda anterior
    ///     anulada y el conteo de cuotas de sepelio pagadas reinicia desde el mes del reingreso).
    /// </summary>
    public class SocioReingreso
    {
        public const string ModalidadContinuidad = "CONTINUIDAD";
        public const string ModalidadNuevo = "NUEVO";

        public int Id_Reingreso { get; set; }

        /// <summary>Entidad del socio reingresado.</summary>
        public int Id_Entidad { get; set; }
        public Entidad? Entidad { get; set; }

        /// <summary>Baja por morosidad que se revierte con este reingreso.</summary>
        public int Id_Baja { get; set; }
        public EntidadBaja? Baja { get; set; }

        public DateTime Fecha_Reingreso { get; set; }

        /// <summary>CONTINUIDAD o NUEVO.</summary>
        public string Modalidad { get; set; } = null!;

        /// <summary>Usuario que registró el reingreso.</summary>
        public int Id_Usuario { get; set; }
        public Usuario? Usuario { get; set; }
    }
}
