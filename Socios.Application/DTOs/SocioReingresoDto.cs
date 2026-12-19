using System.ComponentModel.DataAnnotations;

namespace Socios.Application.DTOs
{
    /// <summary>
    /// Datos para reingresar a un socio dado de baja por morosidad. El método de pago y el importe
    /// confirmado solo se usan en la modalidad CONTINUIDAD (antes de los 6 meses de la baja), donde
    /// el reingreso cobra toda la deuda. En la modalidad NUEVO no se cobra nada y se ignoran.
    /// </summary>
    public class SocioReingresoDto
    {
        [Required(ErrorMessage = "El id del socio es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El id del socio no es válido.")]
        public int? IdSocio { get; set; }

        /// <summary>Método de pago del cobro de la deuda (modalidad CONTINUIDAD).</summary>
        public int? IdMetodoPago { get; set; }

        /// <summary>Cuenta donde ingresa el dinero. Obligatoria si el método no es efectivo.</summary>
        public int? IdCuenta { get; set; }

        /// <summary>
        /// Total que el usuario vio en la simulación y confirma cobrar (modalidad CONTINUIDAD). Si
        /// el total cambió desde la simulación (por ejemplo, por un cambio de importes), el
        /// reingreso no se hace, para no cobrar un importe distinto del informado al socio.
        /// </summary>
        [Range(typeof(decimal), "0", "999999999", ErrorMessage = "El importe confirmado no es válido.")]
        public decimal? ImporteConfirmado { get; set; }
    }

    /// <summary>Una cuota que el reingreso cobra (CONTINUIDAD) o anula (NUEVO).</summary>
    public class SocioReingresoCuotaDto
    {
        /// <summary>Id de la cuota existente; null si es un mes de inactividad que se genera al reingresar.</summary>
        public int? IdCuota { get; set; }
        public string Concepto { get; set; } = null!;
        public int Mes { get; set; }
        public int Anio { get; set; }

        /// <summary>VENCIDA, PENDIENTE o A GENERAR.</summary>
        public string Estado { get; set; } = null!;

        /// <summary>Monto que se cobra (o el que tenía, si se anula).</summary>
        public decimal Monto { get; set; }
    }

    /// <summary>
    /// Simulación del reingreso: qué modalidad corresponde hoy, qué se cobra y qué se anula.
    /// No modifica nada.
    /// </summary>
    public class SocioReingresoSimulacionDto
    {
        public int IdSocio { get; set; }
        public int IdEntidad { get; set; }
        public string? Apellido { get; set; }
        public string? Nombre { get; set; }
        public string? Dni { get; set; }

        public DateTime FechaBaja { get; set; }
        public string MotivoBaja { get; set; } = null!;
        public DateTime FechaReingreso { get; set; }

        /// <summary>Meses completos transcurridos desde la baja.</summary>
        public int MesesDesdeBaja { get; set; }

        /// <summary>
        /// CONTINUIDAD (menos de 6 meses: paga todo y conserva beneficios) o NUEVO (6 meses o
        /// más: arranca como socio nuevo).
        /// </summary>
        public string Modalidad { get; set; } = null!;
        public string DescripcionModalidad { get; set; } = null!;

        /// <summary>Fecha desde la cual el reingreso pasa a la modalidad NUEVO.</summary>
        public DateTime FechaLimiteContinuidad { get; set; }

        /// <summary>CONTINUIDAD: cuotas adeudadas y meses de inactividad que se cobran.</summary>
        public List<SocioReingresoCuotaDto> CuotasACobrar { get; set; } = new();
        public decimal TotalACobrar { get; set; }

        /// <summary>NUEVO: cuotas de socio y sepelio adeudadas que se anulan.</summary>
        public List<SocioReingresoCuotaDto> CuotasAAnular { get; set; } = new();

        /// <summary>Si el socio tenía sepelio antes del reingreso.</summary>
        public bool TeniaSepelio { get; set; }

        /// <summary>Si conserva el sepelio después del reingreso.</summary>
        public bool ConservaSepelio { get; set; }

        /// <summary>Explicación cuando pierde el sepelio o reinicia la carencia; null si no aplica.</summary>
        public string? AvisoSepelio { get; set; }
    }

    /// <summary>Resultado del reingreso.</summary>
    public class SocioReingresoResultadoDto
    {
        public string Mensaje { get; set; } = null!;
        public string Modalidad { get; set; } = null!;
        public int CuotasGeneradas { get; set; }
        public int CuotasCobradas { get; set; }
        public decimal TotalCobrado { get; set; }

        /// <summary>Movimientos de caja generados (uno por cuota): con cada uno se pide el comprobante.</summary>
        public List<int> Movimientos { get; set; } = new();
        public int CuotasAnuladas { get; set; }
        public bool ConservaSepelio { get; set; }
        public string? AvisoSepelio { get; set; }
    }
}
