using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.Pagos
{
    /// <summary>
    /// Casos de uso del cobro de cuotas. Coordina QUÉ hay que hacer (reglas de negocio) y
    /// delega el acceso a datos en los repositorios y la confirmación en la unidad de trabajo.
    /// </summary>
    public class PagoCuotaUseCase : IPagoCuotaUseCase
    {
        private readonly ICuotaRepository _cuotas;
        private readonly ITipoCuotaRepository _tiposCuota;
        private readonly ICajaRepository _caja;
        private readonly IEstadoCajaDiariaRepository _cajasDiarias;
        private readonly IMetodoPagoRepository _metodosPago;
        private readonly ICuentaRepository _cuentas;
        private readonly IDetalleMovimientoRepository _detallesMovimiento;
        private readonly IComprobantePagoPdf _comprobantePdf;
        private readonly IUnitOfWork _unitOfWork;

        private const string EstadoPendiente = "PENDIENTE";
        private const string EstadoVencida = "VENCIDA";
        private const string EstadoPagado = "PAGADO";
        private const string TipoIngreso = "INGRESO";
        private const string ConceptoSocio = "SOCIO";
        private const string ConceptoSepelio = "SEPELIO";

        private static readonly string[] Meses =
            { "ENE", "FEB", "MAR", "ABR", "MAY", "JUN", "JUL", "AGO", "SEP", "OCT", "NOV", "DIC" };

        public PagoCuotaUseCase(
            ICuotaRepository cuotas,
            ITipoCuotaRepository tiposCuota,
            ICajaRepository caja,
            IEstadoCajaDiariaRepository cajasDiarias,
            IMetodoPagoRepository metodosPago,
            ICuentaRepository cuentas,
            IDetalleMovimientoRepository detallesMovimiento,
            IComprobantePagoPdf comprobantePdf,
            IUnitOfWork unitOfWork)
        {
            _cuotas = cuotas;
            _tiposCuota = tiposCuota;
            _caja = caja;
            _cajasDiarias = cajasDiarias;
            _metodosPago = metodosPago;
            _cuentas = cuentas;
            _detallesMovimiento = detallesMovimiento;
            _comprobantePdf = comprobantePdf;
            _unitOfWork = unitOfWork;
        }

        public async Task<CuotaImporteACobrarDto> ObtenerImporteACobrarAsync(int idCuota)
        {
            // Trae la cuota con su tipo (concepto e importe vigente de configuración).
            var cuota = await _cuotas.ObtenerPorIdAsync(idCuota)
                ?? throw new RecursoNoEncontradoException("No se encontró la cuota solicitada.");
            var tipoCuota = cuota.TipoCuota
                ?? throw new InvalidOperationException("La cuota no tiene tipo de cuota asociado.");

            ValidarQueSeaPagable(cuota);

            var dto = ArmarImporte(cuota, tipoCuota);

            // Socio y sepelio de un mes se cobran juntas: se informa la otra y el total.
            var conjunta = await ObtenerCuotaConjuntaAsync(cuota, tipoCuota, bloquear: false);
            if (conjunta is not null)
                dto.CuotaConjunta = ArmarImporte(conjunta, conjunta.TipoCuota!);

            dto.TotalACobrar = dto.MontoACobrar + (dto.CuotaConjunta?.MontoACobrar ?? 0);
            return dto;
        }

        /// <summary>
        /// Cobra una cuota. Reglas:
        ///   - El usuario tiene que tener una caja abierta (APERTURA sin CIERRE): el ingreso se
        ///     registra en esa caja.
        ///   - Método de pago EFECTIVO: la cuenta es siempre EFECTIVO. Otro método (ej.
        ///     transferencia): la cuenta es obligatoria, tiene que estar ACTIVA y no puede ser
        ///     la de EFECTIVO.
        ///   - Solo se cobran cuotas PENDIENTES (no PAGADAS ni ANULADAS).
        ///   - La cuota de socio y la de sepelio de un mismo mes no se pagan por separado: si el
        ///     mes tiene la otra impaga, se cobran las dos en la misma operación.
        ///   - Monto: al día → su monto; vencida (pendiente con la fecha de vencimiento ya pasada)
        ///     → el valor actual de configuración (salvo nicho, que se cobra por su monto
        ///     financiado). El monto de la cuota se actualiza al valor cobrado, para que la cuota
        ///     y la caja digan lo mismo.
        ///   - Por cada cuota se registra un INGRESO en caja con el detalle "CUOTA {concepto}" y
        ///     la cuota pasa a PAGADO vinculada a ese movimiento. Los movimientos de una misma
        ///     operación comparten fecha y hora: así el comprobante los detalla juntos.
        /// Todo en una sola transacción, con las filas de las cuotas bloqueadas: si dos personas
        /// cobran la misma cuota a la vez (o hay doble clic), solo pasa el primero.
        /// </summary>
        public async Task<CuotaPagoResultadoDto> PagarAsync(CuotaPagarDto dto, int idUsuario)
        {
            var metodoPago = await _metodosPago.ObtenerPorIdAsync(dto.IdMetodoPago!.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró el método de pago indicado.");
            var cuenta = await ResolverCuentaAsync(metodoPago, dto.IdCuenta);

            return await _unitOfWork.EjecutarEnTransaccionAsync(async () =>
            {
                // Bloqueo compartido de las cajas: los cobros no se frenan entre sí, pero no
                // conviven con un cierre en curso. La caja abierta se busca DESPUÉS del bloqueo,
                // así el cobro nunca cae en una caja que se acaba de cerrar (y el cierre no
                // cuadra contra un efectivo que cambió por debajo).
                await _cajasDiarias.BloquearCajasCompartidoAsync();

                // Regla de negocio: solo se cobra con la caja abierta.
                var cajaAbierta = await _cajasDiarias.ObtenerCajaAbiertaAsync(idUsuario)
                    ?? throw new ReglaNegocioException("No tiene una caja abierta: debe abrir la caja antes de cobrar.");

                // Bloquea la fila de la cuota hasta el final de la transacción.
                var cuota = await _cuotas.ObtenerParaPagoAsync(dto.IdCuota!.Value)
                    ?? throw new RecursoNoEncontradoException("No se encontró la cuota solicitada.");

                ValidarQueSeaPagable(cuota);

                var tipoCuota = await _tiposCuota.ObtenerPorIdAsync(cuota.Id_TipoCuota)
                    ?? throw new InvalidOperationException("La cuota no tiene tipo de cuota asociado.");

                // Regla de negocio: socio y sepelio del mismo mes se cobran juntas (también bloqueada).
                var conjunta = await ObtenerCuotaConjuntaAsync(cuota, tipoCuota, bloquear: true);

                var ahora = DateTime.Now;
                var resultado = new CuotaPagoResultadoDto();
                var movimiento = await RegistrarCobroAsync(cuota, tipoCuota, cajaAbierta, metodoPago, cuenta, ahora, resultado);
                var movimientos = new List<Caja> { movimiento };
                if (conjunta is not null)
                    movimientos.Add(await RegistrarCobroAsync(conjunta, conjunta.TipoCuota!, cajaAbierta, metodoPago, cuenta, ahora, resultado));

                await _unitOfWork.GuardarCambiosAsync();

                // Los Id de los movimientos se completan al guardar.
                foreach (var (cobrada, mov) in resultado.Cuotas.Zip(movimientos))
                    cobrada.IdMovimiento = mov.Id_Movimiento;

                resultado.Mensaje = conjunta is null
                    ? "La cuota fue cobrada correctamente."
                    : $"Se cobraron juntas la cuota de socio y la de sepelio de {Meses[cuota.Mes_Periodo - 1]} {cuota.Anio_Periodo}.";
                resultado.IdMovimiento = movimiento.Id_Movimiento;
                resultado.IdCuota = cuota.Id_Deuda;
                resultado.MontoCobrado = resultado.Cuotas.Sum(c => c.Monto);
                return resultado;
            });
        }

        public async Task<byte[]> GenerarComprobanteAsync(int idMovimiento)
        {
            var comprobante = await _caja.ObtenerComprobantePagoAsync(idMovimiento)
                ?? throw new RecursoNoEncontradoException("No se encontró el pago de cuota indicado.");

            return _comprobantePdf.Generar(comprobante);
        }

        /// <summary>
        /// Registra el INGRESO en caja de una cuota y la deja PAGADA, vinculada al movimiento y con
        /// el monto cobrado (al día: su monto; vencida: el importe vigente, salvo NICHO).
        /// </summary>
        private async Task<Caja> RegistrarCobroAsync(Cuota cuota, TipoCuota tipoCuota, EstadoCajaDiaria cajaAbierta,
            MetodoPago metodoPago, Cuenta cuenta, DateTime fechaHora, CuotaPagoResultadoDto resultado)
        {
            var monto = CalcularMontoACobrar(cuota, tipoCuota);

            // Cada concepto tiene su detalle de movimiento: "CUOTA SOCIO", "CUOTA SEPELIO", "CUOTA NICHO".
            var nombreDetalle = $"CUOTA {tipoCuota.Concepto}";
            var detalle = await _detallesMovimiento.ObtenerPorNombreAsync(nombreDetalle)
                ?? throw new ReglaNegocioException($"No está configurado el detalle de movimiento '{nombreDetalle}'.");

            var movimiento = new Caja
            {
                Id_CajaDiaria = cajaAbierta.Id_CajaDiaria,
                FechaHoraMov = fechaHora,
                Tipo_Movimiento = TipoIngreso,
                Id_Entidad = cuota.Id_Entidad,
                Monto = monto,
                Id_MetodoPago = metodoPago.Id_MetodoPago,
                Id_Cuenta = cuenta.Id_Cuenta,
                Id_Detmov = detalle.Id_Detmov,
                Observacion = $"PAGO CUOTA {tipoCuota.Concepto} {Meses[cuota.Mes_Periodo - 1]} {cuota.Anio_Periodo}"
            };
            _caja.Agregar(movimiento);

            // La cuota queda pagada y vinculada al movimiento (EF completa el Id al insertar).
            cuota.Caja = movimiento;
            cuota.Estado = EstadoPagado;
            cuota.Monto = monto;

            resultado.Cuotas.Add(new CuotaCobradaDto
            {
                IdCuota = cuota.Id_Deuda,
                Concepto = tipoCuota.Concepto,
                Mes = cuota.Mes_Periodo,
                Anio = cuota.Anio_Periodo,
                Monto = monto
            });

            return movimiento;
        }

        /// <summary>
        /// La otra cuota del mismo mes que se cobra junto con esta: para una de SOCIO, la de SEPELIO
        /// impaga del mismo período, y viceversa. Para otros conceptos (NICHO), ninguna.
        /// </summary>
        private Task<Cuota?> ObtenerCuotaConjuntaAsync(Cuota cuota, TipoCuota tipoCuota, bool bloquear)
        {
            var otroConcepto = tipoCuota.Concepto switch
            {
                ConceptoSocio => ConceptoSepelio,
                ConceptoSepelio => ConceptoSocio,
                _ => null
            };

            return otroConcepto is null
                ? Task.FromResult<Cuota?>(null)
                : _cuotas.ObtenerAdeudadaDelPeriodoAsync(cuota.Id_Entidad, cuota.Mes_Periodo, cuota.Anio_Periodo,
                    otroConcepto, bloquear);
        }

        /// <summary>Importe a cobrar de una cuota, para mostrar antes de confirmar el cobro.</summary>
        private static CuotaImporteACobrarDto ArmarImporte(Cuota cuota, TipoCuota tipoCuota)
        {
            var montoACobrar = CalcularMontoACobrar(cuota, tipoCuota);
            return new CuotaImporteACobrarDto
            {
                IdCuota = cuota.Id_Deuda,
                // Igual que la grilla: una pendiente con la fecha de vencimiento pasada se muestra
                // como VENCIDA (en la base sigue PENDIENTE).
                Estado = EstaVencida(cuota) ? EstadoVencida : cuota.Estado,
                Concepto = tipoCuota.Concepto,
                Mes = cuota.Mes_Periodo,
                Anio = cuota.Anio_Periodo,
                FechaVencimiento = cuota.FechaVencimiento,
                Vencida = EstaVencida(cuota),
                MontoOriginal = cuota.Monto,
                MontoACobrar = montoACobrar,
                ActualizadaAValorVigente = montoACobrar != cuota.Monto,
                TotalACobrar = montoACobrar
            };
        }

        /// <summary>Solo se cobran cuotas adeudadas: PENDIENTE o VENCIDA.</summary>
        private static void ValidarQueSeaPagable(Cuota cuota)
        {
            if (cuota.Estado == EstadoPagado)
                throw new ReglaNegocioException("La cuota ya está paga.");

            if (cuota.Estado != EstadoPendiente && cuota.Estado != EstadoVencida)
                throw new ReglaNegocioException($"No se puede cobrar una cuota en estado {cuota.Estado}.");
        }

        /// <summary>
        /// Monto a cobrar (al día: su monto; vencida: el importe vigente, salvo NICHO). La regla vive
        /// en <see cref="MontoCuotaACobrar"/>, compartida con el estado de cuenta y el reporte de deudas.
        /// </summary>
        private static decimal CalcularMontoACobrar(Cuota cuota, TipoCuota tipoCuota) =>
            MontoCuotaACobrar.Calcular(cuota.Estado, tipoCuota.Concepto, cuota.FechaVencimiento,
                cuota.Monto, tipoCuota.Importe, DateTime.Today);

        /// <summary>
        /// Vencida: sigue PENDIENTE y su fecha de vencimiento ya pasó (o tiene el estado VENCIDA
        /// guardado). La regla vive en <see cref="MontoCuotaACobrar.EstaVencida"/>.
        /// </summary>
        private static bool EstaVencida(Cuota cuota) =>
            MontoCuotaACobrar.EstaVencida(cuota.Estado, cuota.FechaVencimiento, DateTime.Today);

        /// <summary>
        /// Cuenta donde ingresa el dinero según el método de pago (la regla vive en
        /// <see cref="CuentaSegunMetodoPago"/>, compartida con los movimientos de caja).
        /// </summary>
        private Task<Cuenta> ResolverCuentaAsync(MetodoPago metodoPago, int? idCuenta) =>
            CuentaSegunMetodoPago.ResolverAsync(_cuentas, metodoPago, idCuenta);
    }
}
