namespace Socios.Domain.Entities
{
    /// <summary>
    /// Registro de auditoría de un cambio del importe de un tipo de cuota (SOCIO o SEPELIO):
    /// cuándo se cambió, quién lo cambió y de qué importe a qué importe. Se graba en la misma
    /// transacción que el cambio, así que no puede haber un cambio sin su registro.
    /// </summary>
    public class AuditoriaImporteCuota
    {
        public int Id_Auditoria { get; set; }

        /// <summary>Tipo de cuota cuyo importe cambió.</summary>
        public int Id_TipoCuota { get; set; }
        public TipoCuota? TipoCuota { get; set; }

        /// <summary>Fecha y hora del cambio (hora local del negocio).</summary>
        public DateTime FechaHora { get; set; }

        /// <summary>Usuario que hizo el cambio.</summary>
        public int Id_Usuario { get; set; }
        public Usuario? Usuario { get; set; }

        public decimal ImporteAnterior { get; set; }
        public decimal ImporteNuevo { get; set; }
    }
}
