namespace Socios.Application.DTOs
{
    /// <summary>
    /// Motivo disponible en la pantalla "Movimiento", con lo que exige, para que el frontend
    /// arme la pantalla (qué entidades ofrecer, si pide prestación, si deja elegir el tipo).
    /// </summary>
    public class MotivoMovimientoDto
    {
        public int IdMotivo { get; set; }

        public string Nombre { get; set; } = null!;

        /// <summary>INGRESO o EGRESO cuando lo fija el motivo; null si se elige (AJUSTE).</summary>
        public string? TipoFijo { get; set; }

        /// <summary>
        /// Qué entidad acepta: COLABORADOR, PROVEEDOR, EMPLEADO (activos), CUALQUIERA o CENTRO
        /// (automática, no se elige).
        /// </summary>
        public string Entidad { get; set; } = null!;

        /// <summary>Si el movimiento corresponde a una prestación (colaboración, pago a proveedor).</summary>
        public bool LlevaPrestacion { get; set; }
    }

    /// <summary>Resultado del alta de un movimiento. Con IdMovimiento se pide el comprobante.</summary>
    public class MovimientoCajaResultadoDto
    {
        public string Mensaje { get; set; } = null!;
        public int IdMovimiento { get; set; }
        public int NroCaja { get; set; }
        public DateTime FechaHora { get; set; }
        public string Tipo { get; set; } = null!;
        public string Motivo { get; set; } = null!;
        public int IdEntidad { get; set; }
        public string? Prestacion { get; set; }
        public decimal Importe { get; set; }
        public string Cuenta { get; set; } = null!;
        public string? Observacion { get; set; }
    }

    /// <summary>Datos de un movimiento de la pantalla "Movimiento" listos para imprimir su comprobante.</summary>
    public class ComprobanteMovimientoDto
    {
        public int IdMovimiento { get; set; }
        public DateTime FechaHora { get; set; }
        public string Tipo { get; set; } = null!;
        public string Motivo { get; set; } = null!;
        public string? Prestacion { get; set; }
        public decimal Importe { get; set; }
        public string MetodoPago { get; set; } = null!;
        public string Cuenta { get; set; } = null!;
        public string? Observacion { get; set; }

        public int IdEntidad { get; set; }
        public string? RazonSocial { get; set; }
        public string? Apellido { get; set; }
        public string? Nombre { get; set; }
        public string? Dni { get; set; }
        public string? CuitCuil { get; set; }
        public string? Calle { get; set; }
        public int? Altura { get; set; }
        public string? Ciudad { get; set; }

        /// <summary>Usuario que lo registró (dueño de la caja) y número de caja.</summary>
        public string Cajero { get; set; } = null!;
        public int NroCaja { get; set; }
    }
}
