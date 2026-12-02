namespace Socios.Domain.Entities
{
    /// <summary>
    /// Registro de auditoría de un cambio del tope de edad (rango etario) de un plan de sepelio:
    /// cuándo se cambió, quién lo cambió y de qué valor a qué valor. Se graba en la misma
    /// transacción que el cambio, así que no puede haber un cambio sin su registro.
    /// </summary>
    public class AuditoriaEdadTope
    {
        public int Id_Auditoria { get; set; }

        /// <summary>Plan (tramo "hasta el tope") cuyo tope cambió.</summary>
        public int Id_TipoPlan { get; set; }
        public TipoPlan? TipoPlan { get; set; }

        /// <summary>Fecha y hora del cambio (hora local del negocio).</summary>
        public DateTime FechaHora { get; set; }

        /// <summary>Usuario que hizo el cambio.</summary>
        public int Id_Usuario { get; set; }
        public Usuario? Usuario { get; set; }

        public int EdadTopeAnterior { get; set; }
        public int EdadTopeNueva { get; set; }
    }
}
