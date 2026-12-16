using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Cuotas;
using Socios.Application.UseCases.Pagos;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.Socios
{
    /// <summary>
    /// Reingreso de un socio dado de baja por morosidad (motivo MORA). Reglas:
    ///   - Solo se reingresa a un socio INACTIVO cuya última baja fue por MORA, y una sola vez.
    ///   - Menos de 6 meses desde la baja → modalidad CONTINUIDAD: debe pagar, en la misma
    ///     operación, todas las cuotas de socio y sepelio adeudadas más las de los meses de
    ///     inactividad (desde el mes de la baja hasta el mes actual, que se generan al reingresar).
    ///     Sin el pago total no se reingresa. Conserva antigüedad y beneficios, incluido el sepelio.
    ///   - 6 meses o más desde la baja → modalidad NUEVO: arranca como un socio nuevo. Las cuotas de
    ///     socio y sepelio adeudadas se anulan y los meses de inactividad no se generan. Si tenía
    ///     sepelio, se le aplica el tope de adhesión (desde los 70 años no puede): si lo alcanzó (o no tiene fecha de
    ///     nacimiento para verificarlo) pierde el sepelio; si no, lo conserva con su plan, pero el
    ///     conteo de 6 cuotas de sepelio pagadas reinicia desde el mes del reingreso.
    ///   - Las cuotas de NICHO no se tocan en ninguna modalidad: su financiación sigue su curso.
    /// </summary>
    public class SocioReingresoUseCase : ISocioReingresoUseCase
    {
        /// <summary>Meses desde la baja a partir de los cuales el socio reingresa como nuevo.</summary>
        public const int MesesLimiteContinuidad = 6;

        private const int IdTipoSocio = 1;
        private const string EstadoActivo = "ACTIVO";
        private const string EstadoPendiente = "PENDIENTE";
        private const string EstadoPagado = "PAGADO";
        private const string EstadoAnulada = "ANULADA";
        private const string EstadoAGenerar = "A GENERAR";
        private const string MotivoMora = "MORA";
        private const string ConceptoSocio = "SOCIO";
        private const string ConceptoSepelio = "SEPELIO";
        private const string SepelioNo = "NO";
        private const string TipoIngreso = "INGRESO";

        private static readonly string[] Meses =
            { "ENE", "FEB", "MAR", "ABR", "MAY", "JUN", "JUL", "AGO", "SEP", "OCT", "NOV", "DIC" };

        private readonly ISocioRepository _socios;
        private readonly IEntidadTipoRepository _entidadesTipo;
        private readonly IEntidadBajaRepository _bajas;
        private readonly ISocioReingresoRepository _reingresos;
        private readonly ICuotaRepository _cuotas;
        private readonly ITipoCuotaRepository _tiposCuota;
        private readonly ITipoPlanRepository _tiposPlan;
        private readonly ICajaRepository _caja;
        private readonly IEstadoCajaDiariaRepository _cajasDiarias;
        private readonly IMetodoPagoRepository _metodosPago;
        private readonly ICuentaRepository _cuentas;
        private readonly IDetalleMovimientoRepository _detallesMovimiento;
        private readonly IUnitOfWork _unitOfWork;

        public SocioReingresoUseCase(
            ISocioRepository socios,
            IEntidadTipoRepository entidadesTipo,
            IEntidadBajaRepository bajas,
            ISocioReingresoRepository reingresos,
            ICuotaRepository cuotas,
            ITipoCuotaRepository tiposCuota,
            ITipoPlanRepository tiposPlan,
            ICajaRepository caja,
            IEstadoCajaDiariaRepository cajasDiarias,
            IMetodoPagoRepository metodosPago,
            ICuentaRepository cuentas,
            IDetalleMovimientoRepository detallesMovimiento,
            IUnitOfWork unitOfWork)
        {
            _socios = socios;
            _entidadesTipo = entidadesTipo;
            _bajas = bajas;
            _reingresos = reingresos;
            _cuotas = cuotas;
            _tiposCuota = tiposCuota;
            _tiposPlan = tiposPlan;
            _caja = caja;
            _cajasDiarias = cajasDiarias;
            _metodosPago = metodosPago;
            _cuentas = cuentas;
            _detallesMovimiento = detallesMovimiento;
            _unitOfWork = unitOfWork;
        }

        public async Task<SocioReingresoSimulacionDto> SimularAsync(int idSocio)
        {
            var plan = await ArmarPlanAsync(idSocio, DateTime.Today, bloquear: false);
            return plan.Simulacion;
        }

        public async Task<SocioReingresoResultadoDto> ReingresarAsync(SocioReingresoDto dto, int idUsuario)
        {
            var hoy = DateTime.Today;

            return await _unitOfWork.EjecutarEnTransaccionAsync(async () =>
            {
                // Mismo orden de bloqueos que el cobro de cuotas: primero las cajas (compartido,
                // para no convivir con un cierre en curso) y después las cuotas del socio.
                await _cajasDiarias.BloquearCajasCompartidoAsync();

                var plan = await ArmarPlanAsync(dto.IdSocio!.Value, hoy, bloquear: true);
                var simulacion = plan.Simulacion;

                var resultado = new SocioReingresoResultadoDto
                {
                    Modalidad = simulacion.Modalidad,
                    ConservaSepelio = simulacion.ConservaSepelio,
                    AvisoSepelio = simulacion.AvisoSepelio
                };

                if (simulacion.Modalidad == SocioReingreso.ModalidadContinuidad)
                    await CobrarDeudaAsync(plan, dto, idUsuario, hoy, resultado);
                else
                    AnularDeuda(plan, resultado);

                // Reactivar y registrar el reingreso (el índice único impide un segundo reingreso).
                plan.EntidadTipo.Estado = EstadoActivo;
                _reingresos.Agregar(new SocioReingreso
                {
                    Id_Entidad = plan.Socio.Id_Entidad,
                    Id_Baja = plan.Baja.Id_Baja,
                    Fecha_Reingreso = hoy,
                    Modalidad = simulacion.Modalidad,
                    Id_Usuario = idUsuario
                });

                await _unitOfWork.GuardarCambiosAsync();

                // Los Id de los movimientos se completan al guardar.
                resultado.Movimientos = plan.Movimientos.Select(m => m.Id_Movimiento).ToList();
                resultado.Mensaje = simulacion.Modalidad == SocioReingreso.ModalidadContinuidad
                    ? "El socio fue reingresado correctamente: se cobró la deuda y conserva sus beneficios."
                    : "El socio fue reingresado correctamente como socio nuevo.";

                return resultado;
            });
        }

        /// <summary>
        /// CONTINUIDAD: cobra todas las cuotas adeudadas y genera y cobra los meses de inactividad.
        /// Exige caja abierta, método de pago y que el total coincida con el confirmado.
        /// </summary>
        private async Task CobrarDeudaAsync(PlanReingreso plan, SocioReingresoDto dto, int idUsuario,
            DateTime hoy, SocioReingresoResultadoDto resultado)
        {
            var total = plan.Simulacion.TotalACobrar;
            if (total == 0)
                return;

            if (dto.IdMetodoPago is null)
                throw new ReglaNegocioException("Debe indicar el método de pago para cobrar la deuda del reingreso.");

            if (dto.ImporteConfirmado is null)
                throw new ReglaNegocioException($"Debe confirmar el importe total a cobrar (${total:N2}).");

            if (dto.ImporteConfirmado.Value != total)
                throw new ReglaNegocioException(
                    $"El total a cobrar cambió: ahora es ${total:N2} (se confirmó ${dto.ImporteConfirmado.Value:N2}). " +
                    "Vuelva a simular el reingreso y confirme el nuevo importe.");

            var metodoPago = await _metodosPago.ObtenerPorIdAsync(dto.IdMetodoPago.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró el método de pago indicado.");
            var cuenta = await CuentaSegunMetodoPago.ResolverAsync(_cuentas, metodoPago, dto.IdCuenta);

            var cajaAbierta = await _cajasDiarias.ObtenerCajaAbiertaAsync(idUsuario)
                ?? throw new ReglaNegocioException("No tiene una caja abierta: debe abrir la caja antes de cobrar.");

            var detalles = new Dictionary<string, DetalleMovimiento>();
            async Task<DetalleMovimiento> DetalleAsync(string concepto)
            {
                if (detalles.TryGetValue(concepto, out var d))
                    return d;
                var nombre = $"CUOTA {concepto}";
                d = await _detallesMovimiento.ObtenerPorNombreAsync(nombre)
                    ?? throw new ReglaNegocioException($"No está configurado el detalle de movimiento '{nombre}'.");
                detalles[concepto] = d;
                return d;
            }

            var ahora = DateTime.Now;

            // Cuotas existentes adeudadas: al valor que corresponde hoy (vencidas, al vigente).
            foreach (var (cuota, monto) in plan.CuotasExistentes)
            {
                RegistrarCobro(cuota, cuota.TipoCuota!.Concepto, monto, await DetalleAsync(cuota.TipoCuota.Concepto));
                resultado.CuotasCobradas++;
            }

            // Meses de inactividad: se generan y se cobran en el acto.
            foreach (var g in plan.CuotasAGenerar)
            {
                var cuota = new Cuota
                {
                    Id_Entidad = plan.Socio.Id_Entidad,
                    Mes_Periodo = g.Periodo.Month,
                    Anio_Periodo = g.Periodo.Year,
                    Id_TipoCuota = g.TipoCuota.Id_TipoCuota,
                    Monto = g.TipoCuota.Importe,
                    FechaHoraGeneracion = ahora,
                    FechaVencimiento = hoy,
                    Estado = EstadoPendiente
                };
                _cuotas.Agregar(cuota);
                resultado.CuotasGeneradas++;

                RegistrarCobro(cuota, g.Concepto, g.TipoCuota.Importe, await DetalleAsync(g.Concepto));
                resultado.CuotasCobradas++;
            }

            resultado.TotalCobrado = total;

            // Igual que el cobro de una cuota: un INGRESO en caja por cuota, y la cuota queda
            // PAGADA, vinculada al movimiento y con el monto efectivamente cobrado.
            void RegistrarCobro(Cuota cuota, string concepto, decimal monto, DetalleMovimiento detalle)
            {
                var movimiento = new Caja
                {
                    Id_CajaDiaria = cajaAbierta.Id_CajaDiaria,
                    FechaHoraMov = ahora,
                    Tipo_Movimiento = TipoIngreso,
                    Id_Entidad = plan.Socio.Id_Entidad,
                    Monto = monto,
                    Id_MetodoPago = metodoPago.Id_MetodoPago,
                    Id_Cuenta = cuenta.Id_Cuenta,
                    Id_Detmov = detalle.Id_Detmov,
                    Observacion = $"PAGO CUOTA {concepto} {Meses[cuota.Mes_Periodo - 1]} {cuota.Anio_Periodo}"
                };
                _caja.Agregar(movimiento);
                plan.Movimientos.Add(movimiento);

                cuota.Caja = movimiento;
                cuota.Estado = EstadoPagado;
                cuota.Monto = monto;
            }
        }

        /// <summary>NUEVO: anula la deuda de socio y sepelio y, si corresponde, quita el sepelio.</summary>
        private static void AnularDeuda(PlanReingreso plan, SocioReingresoResultadoDto resultado)
        {
            foreach (var (cuota, _) in plan.CuotasExistentes)
            {
                cuota.Estado = EstadoAnulada;
                resultado.CuotasAnuladas++;
            }

            if (plan.Simulacion.TeniaSepelio && !plan.Simulacion.ConservaSepelio)
                plan.Socio.Sepelio = SepelioNo;
        }

        /// <summary>
        /// Valida que el socio pueda reingresar y arma qué hay que hacer hoy. Con 'bloquear', las
        /// cuotas adeudadas quedan bloqueadas hasta el final de la transacción en curso.
        /// </summary>
        private async Task<PlanReingreso> ArmarPlanAsync(int idSocio, DateTime hoy, bool bloquear)
        {
            var socio = await _socios.ObtenerConEntidadAsync(idSocio)
                ?? throw new RecursoNoEncontradoException("No se encontró el socio indicado.");
            var entidad = socio.Entidad
                ?? throw new InvalidOperationException("El socio no tiene una entidad asociada.");

            var entidadTipo = await _entidadesTipo.ObtenerPorEntidadYTipoAsync(socio.Id_Entidad, IdTipoSocio)
                ?? throw new RecursoNoEncontradoException("El socio no tiene un registro de tipo 'Socio'.");

            if (entidadTipo.Estado == EstadoActivo)
                throw new ReglaNegocioException("El socio está activo: solo se puede reingresar a un socio dado de baja.");

            if (await _reingresos.ExisteAsync(socio.Id_Entidad))
                throw new ReglaNegocioException(
                    "El socio ya fue reingresado una vez: un socio dado de baja por morosidad solo puede reingresar una sola vez.");

            var baja = await _bajas.ObtenerUltimaAsync(entidadTipo.Id_EntidadTipo)
                ?? throw new ReglaNegocioException("El socio no tiene una baja registrada.");

            if (!string.Equals(baja.Motivo?.Trim(), MotivoMora, StringComparison.OrdinalIgnoreCase))
                throw new ReglaNegocioException(
                    $"Solo se puede reingresar a un socio dado de baja por morosidad (MORA). La baja de este socio fue por {baja.Motivo}.");

            var fechaBaja = baja.Fecha_Baja.Date;
            var limiteContinuidad = fechaBaja.AddMonths(MesesLimiteContinuidad);
            var continuidad = hoy < limiteContinuidad;
            var teniaSepelio = AdhesionSepelio.TieneSepelio(socio.Sepelio);

            var plan = new PlanReingreso(socio, entidadTipo, baja);
            var sim = plan.Simulacion;
            sim.IdSocio = socio.Id_Socio;
            sim.IdEntidad = socio.Id_Entidad;
            sim.Apellido = entidad.Apellido;
            sim.Nombre = entidad.Nombre;
            sim.Dni = entidad.Dni;
            sim.FechaBaja = fechaBaja;
            sim.MotivoBaja = baja.Motivo!;
            sim.FechaReingreso = hoy;
            sim.MesesDesdeBaja = MesesCompletos(fechaBaja, hoy);
            sim.FechaLimiteContinuidad = limiteContinuidad;
            sim.TeniaSepelio = teniaSepelio;

            var adeudadas = await _cuotas.ObtenerAdeudadasSocioSepelioAsync(socio.Id_Entidad, bloquear);

            if (continuidad)
            {
                sim.Modalidad = SocioReingreso.ModalidadContinuidad;
                sim.DescripcionModalidad =
                    $"Reingresa antes de los {MesesLimiteContinuidad} meses de la baja: debe pagar todas las cuotas " +
                    "adeudadas y las de los meses de inactividad, y conserva sus beneficios (incluido el sepelio).";
                sim.ConservaSepelio = teniaSepelio;

                foreach (var cuota in adeudadas)
                {
                    var concepto = cuota.TipoCuota!.Concepto;
                    var monto = MontoCuotaACobrar.Calcular(cuota.Estado, concepto, cuota.FechaVencimiento,
                        cuota.Monto, cuota.TipoCuota.Importe, hoy);
                    plan.CuotasExistentes.Add((cuota, monto));
                    sim.CuotasACobrar.Add(new SocioReingresoCuotaDto
                    {
                        IdCuota = cuota.Id_Deuda,
                        Concepto = concepto,
                        Mes = cuota.Mes_Periodo,
                        Anio = cuota.Anio_Periodo,
                        Estado = MontoCuotaACobrar.EstadoEfectivo(cuota.Estado, cuota.FechaVencimiento, hoy),
                        Monto = monto
                    });
                }

                await ArmarMesesInactividadAsync(plan, fechaBaja, hoy, teniaSepelio, entidad.Nacimiento);

                sim.CuotasACobrar = sim.CuotasACobrar
                    .OrderBy(c => c.Anio).ThenBy(c => c.Mes).ThenBy(c => c.Concepto == ConceptoSocio ? 0 : 1)
                    .ToList();
                sim.TotalACobrar = sim.CuotasACobrar.Sum(c => c.Monto);
            }
            else
            {
                sim.Modalidad = SocioReingreso.ModalidadNuevo;
                sim.DescripcionModalidad =
                    $"Reingresa a los {MesesLimiteContinuidad} meses o más de la baja: arranca como un socio nuevo. " +
                    "Se anulan las cuotas de socio y sepelio adeudadas y no se cobran los meses de inactividad.";

                foreach (var cuota in adeudadas)
                {
                    plan.CuotasExistentes.Add((cuota, cuota.Monto));
                    sim.CuotasAAnular.Add(new SocioReingresoCuotaDto
                    {
                        IdCuota = cuota.Id_Deuda,
                        Concepto = cuota.TipoCuota!.Concepto,
                        Mes = cuota.Mes_Periodo,
                        Anio = cuota.Anio_Periodo,
                        Estado = MontoCuotaACobrar.EstadoEfectivo(cuota.Estado, cuota.FechaVencimiento, hoy),
                        Monto = cuota.Monto
                    });
                }

                ResolverSepelioComoNuevo(sim, entidad.Nacimiento, hoy);
            }

            return plan;
        }

        /// <summary>
        /// Meses de inactividad (desde el mes de la baja hasta el mes actual) que todavía no tienen
        /// cuota: se agregan como "A GENERAR" al valor vigente. Con sepelio, también la de sepelio,
        /// con el tramo según su plan y su edad actual (igual que la generación de cuotas).
        /// </summary>
        private async Task ArmarMesesInactividadAsync(PlanReingreso plan, DateTime fechaBaja, DateTime hoy,
            bool teniaSepelio, DateTime? nacimiento)
        {
            var desde = new DateTime(fechaBaja.Year, fechaBaja.Month, 1);
            var hasta = new DateTime(hoy.Year, hoy.Month, 1);
            if (desde > hasta)
                return;

            var tipoSocio = await _tiposCuota.ObtenerSocioAsync()
                ?? throw new ReglaNegocioException("No está configurada la cuota del concepto SOCIO.");

            TipoCuota? tipoSepelio = null;
            if (teniaSepelio)
            {
                var planesSepelio = await _tiposPlan.ObtenerSepelioAsync();
                tipoSepelio = TramoSepelio.Resolver(plan.Socio.Plan, nacimiento, planesSepelio, hoy, out var motivo)
                    ?? throw new ReglaNegocioException(
                        $"No se puede calcular la cuota de sepelio del socio: {motivo} Corrija los datos del socio antes de reingresarlo.");
            }

            var existentes = await _cuotas.ObtenerClavesPeriodoAsync(plan.Socio.Id_Entidad,
                desde.Year * 100 + desde.Month, hasta.Year * 100 + hasta.Month);
            var yaExiste = new HashSet<(string, int, int)>(existentes.Select(e => (e.Concepto, e.Mes, e.Anio)));

            for (var periodo = desde; periodo <= hasta; periodo = periodo.AddMonths(1))
            {
                Agregar(ConceptoSocio, tipoSocio, periodo);
                if (tipoSepelio is not null)
                    Agregar(ConceptoSepelio, tipoSepelio, periodo);
            }

            void Agregar(string concepto, TipoCuota tipo, DateTime periodo)
            {
                if (!yaExiste.Add((concepto, periodo.Month, periodo.Year)))
                    return;

                plan.CuotasAGenerar.Add(new CuotaAGenerar(concepto, tipo, periodo));
                plan.Simulacion.CuotasACobrar.Add(new SocioReingresoCuotaDto
                {
                    IdCuota = null,
                    Concepto = concepto,
                    Mes = periodo.Month,
                    Anio = periodo.Year,
                    Estado = EstadoAGenerar,
                    Monto = tipo.Importe
                });
            }
        }

        /// <summary>
        /// NUEVO: el sepelio se trata como una adhesión nueva (tope de 70 años). Si no puede
        /// adherirse lo pierde; si puede, lo conserva con su plan y la carencia reinicia.
        /// </summary>
        private static void ResolverSepelioComoNuevo(SocioReingresoSimulacionDto sim, DateTime? nacimiento, DateTime hoy)
        {
            if (!sim.TeniaSepelio)
            {
                sim.ConservaSepelio = false;
                return;
            }

            try
            {
                AdhesionSepelio.Validar(nacimiento, hoy);
                sim.ConservaSepelio = true;
                sim.AvisoSepelio =
                    $"Conserva el sepelio y su plan, pero el conteo de cuotas de sepelio pagadas reinicia: accede al " +
                    $"servicio cuando pague 6 cuotas de sepelio desde {Meses[hoy.Month - 1]} {hoy.Year}.";
            }
            catch (ReglaNegocioException ex)
            {
                sim.ConservaSepelio = false;
                sim.AvisoSepelio = $"Pierde el sepelio al reingresar como socio nuevo. {ex.Message}";
            }
        }

        /// <summary>Meses completos entre dos fechas (el mes cuenta recién al llegar al mismo día).</summary>
        private static int MesesCompletos(DateTime desde, DateTime hasta)
        {
            var meses = (hasta.Year - desde.Year) * 12 + hasta.Month - desde.Month;
            if (hasta.Day < desde.Day) meses--;
            return Math.Max(meses, 0);
        }

        private sealed record CuotaAGenerar(string Concepto, TipoCuota TipoCuota, DateTime Periodo);

        /// <summary>Lo que se hará al reingresar: entidades trackeadas y la simulación para mostrar.</summary>
        private sealed class PlanReingreso
        {
            public PlanReingreso(Socio socio, EntidadTipo entidadTipo, EntidadBaja baja)
            {
                Socio = socio;
                EntidadTipo = entidadTipo;
                Baja = baja;
            }

            public Socio Socio { get; }
            public EntidadTipo EntidadTipo { get; }
            public EntidadBaja Baja { get; }
            public List<(Cuota Cuota, decimal Monto)> CuotasExistentes { get; } = new();
            public List<CuotaAGenerar> CuotasAGenerar { get; } = new();
            public List<Caja> Movimientos { get; } = new();
            public SocioReingresoSimulacionDto Simulacion { get; } = new();
        }
    }
}
