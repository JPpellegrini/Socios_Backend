namespace Socios.Application.DTOs
{
    /// <summary>
    /// Resultado del cobro de una cuota. Con IdMovimiento se pide (o reimprime) el
    /// comprobante de pago.
    /// </summary>
    public class CuotaPagoResultadoDto
    {
        public string Mensaje { get; set; } = null!;

        /// <summary>Id del movimiento de caja generado (número del comprobante de pago).</summary>
        public int IdMovimiento { get; set; }

        public int IdCuota { get; set; }

        /// <summary>Monto total efectivamente cobrado (incluye la cuota conjunta, si hubo).</summary>
        public decimal MontoCobrado { get; set; }

        /// <summary>
        /// Cuotas cobradas en la operación: la indicada y, si el mes tenía la otra impaga (socio ↔
        /// sepelio), también esa. Cada una tiene su movimiento de caja; el comprobante de cualquiera
        /// de ellos detalla todas.
        /// </summary>
        public List<CuotaCobradaDto> Cuotas { get; set; } = new();
    }

    /// <summary>Una cuota cobrada y su movimiento de caja.</summary>
    public class CuotaCobradaDto
    {
        public int IdCuota { get; set; }
        public string Concepto { get; set; } = null!;
        public int Mes { get; set; }
        public int Anio { get; set; }
        public int IdMovimiento { get; set; }
        public decimal Monto { get; set; }
    }
}
