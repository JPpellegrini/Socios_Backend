using System.Globalization;
using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Pagos;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.CajaDiaria
{
    /// <summary>
    /// Pantalla "Movimiento": registra ingresos y egresos que no son cobro de cuotas ni
    /// transferencias. Cada motivo define el tipo, qué entidad acepta y si lleva prestación
    /// (decisiones del usuario 2026-11-18):
    ///
    ///   Motivo                   Tipo                 Entidad                       Prestación
    ///   COLABORACIÓN             INGRESO              colaborador ACTIVO            la del colaborador
    ///   ALQUILER SALÓN           INGRESO              cualquier entidad             no
    ///   PAGO A PROVEEDOR         EGRESO               proveedor ACTIVO              la del proveedor
    ///   PAGO A EMPLEADOS         EGRESO               empleado ACTIVO               no
    ///   AJUSTE DIFERENCIA CAJA   elige (sobrante =    el Centro (automática)        no
    ///                            INGRESO, faltante =
    ///                            EGRESO)
    ///
    /// Los motivos son filas fijas de detalle_movimientos (no se renombran desde el sistema): por
    /// eso el alquiler del salón es un motivo y no una prestación.
    /// </summary>
    public class MovimientoCajaUseCase : IMovimientoCajaUseCase
    {
        private const string TipoIngreso = "INGRESO";
        private const string TipoEgreso = "EGRESO";
        private const string PrestacionActiva = "ACTIVA";

        // Qué entidad acepta cada motivo (también se informa al frontend).
        private const string EntidadColaborador = "COLABORADOR";
        private const string EntidadProveedor = "PROVEEDOR";
        private const string EntidadEmpleado = "EMPLEADO";
        private const string EntidadCualquiera = "CUALQUIERA";
        private const string EntidadCentro = "CENTRO";

        private const string RazonSocialCentro = "CENTRO DE JUBILADOS Y PENSIONADOS DE ROLDÁN";
        private const int LargoMaximoObservacion = 200;

        private static readonly CultureInfo CulturaAr = CultureInfo.GetCultureInfo("es-AR");

        private sealed record ReglaMotivo(string Nombre, string? TipoFijo, string Entidad, bool LlevaPrestacion);

        /// <summary>Motivos de esta pantalla y sus reglas, en el orden en que se ofrecen.</summary>
        private static readonly ReglaMotivo[] Reglas =
        {
            new("COLABORACIÓN", TipoIngreso, EntidadColaborador, true),
            new("ALQUILER SALÓN", TipoIngreso, EntidadCualquiera, false),
            new("PAGO A PROVEEDOR", TipoEgreso, EntidadProveedor, true),
            new("PAGO A EMPLEADOS", TipoEgreso, EntidadEmpleado, false),
            new(MotivoAjuste, null, EntidadCentro, false),
        };

        /// <summary>El único motivo que admite fecha anterior a hoy (ver <see cref="FechaAjuste"/>).</summary>
        private const string MotivoAjuste = "AJUSTE DIFERENCIA CAJA";

        private static IEnumerable<string> NombresMotivos => Reglas.Select(r => r.Nombre);

        private readonly ICajaRepository _caja;
        private readonly IEstadoCajaDiariaRepository _cajasDiarias;
        private readonly ICuentaRepository _cuentas;
        private readonly IMetodoPagoRepository _metodosPago;
        private readonly IDetalleMovimientoRepository _detallesMovimiento;
        private readonly IEntidadRepository _entidades;
        private readonly IColaboradorRepository _colaboradores;
        private readonly IProveedorRepository _proveedores;
        private readonly IEmpleadoRepository _empleados;
        private readonly IPrestacionRepository _prestaciones;
        private readonly IMovimientoPrestacionRepository _movimientosPrestaciones;
        private readonly IComprobanteMovimientoPdf _comprobantePdf;
        private readonly ICierreContableRepository _cierres;
        private readonly IUnitOfWork _unitOfWork;

        public MovimientoCajaUseCase(
            ICajaRepository caja,
            IEstadoCajaDiariaRepository cajasDiarias,
            ICuentaRepository cuentas,
            IMetodoPagoRepository metodosPago,
            IDetalleMovimientoRepository detallesMovimiento,
            IEntidadRepository entidades,
            IColaboradorRepository colaboradores,
            IProveedorRepository proveedores,
            IEmpleadoRepository empleados,
            IPrestacionRepository prestaciones,
            IMovimientoPrestacionRepository movimientosPrestaciones,
            IComprobanteMovimientoPdf comprobantePdf,
            ICierreContableRepository cierres,
            IUnitOfWork unitOfWork)
        {
            _caja = caja;
            _cajasDiarias = cajasDiarias;
            _cuentas = cuentas;
            _metodosPago = metodosPago;
            _detallesMovimiento = detallesMovimiento;
            _entidades = entidades;
            _colaboradores = colaboradores;
            _proveedores = proveedores;
            _empleados = empleados;
            _prestaciones = prestaciones;
            _movimientosPrestaciones = movimientosPrestaciones;
            _comprobantePdf = comprobantePdf;
            _cierres = cierres;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<MotivoMovimientoDto>> ListarMotivosAsync()
        {
            var detalles = await _detallesMovimiento.ListarPorNombresAsync(NombresMotivos);

            // En el orden de las reglas; un motivo que falte en la base no se ofrece.
            return Reglas
                .Select(r => (Regla: r, Detalle: detalles.FirstOrDefault(d => d.NombreDetalleMovimiento == r.Nombre)))
                .Where(x => x.Detalle is not null)
                .Select(x => new MotivoMovimientoDto
                {
                    IdMotivo = x.Detalle!.Id_Detmov,
                    Nombre = x.Regla.Nombre,
                    TipoFijo = x.Regla.TipoFijo,
                    Entidad = x.Regla.Entidad,
                    LlevaPrestacion = x.Regla.LlevaPrestacion
                })
                .ToList();
        }

        /// <summary>
        /// Registra el movimiento. Además de las reglas de cada motivo (ver la clase):
        ///   - Hace falta caja abierta: el movimiento queda en la caja de quien lo registra.
        ///   - Método y cuenta: EFECTIVO → cuenta EFECTIVO (caja de la cajera) o CAJA FUERTE (no
        ///     afecta su cierre); otro método → cuenta de banco ACTIVA (regla en
        ///     <see cref="CuentaSegunMetodoPago"/>, compartida con el cobro de cuotas).
        ///   - Un EGRESO en EFECTIVO no puede superar el efectivo que el sistema calcula para la caja;
        ///     uno desde la CAJA FUERTE o un banco, el saldo de esa cuenta según el sistema.
        ///   - Observación: el sistema antepone la prestación ("PODOLOGÍA - ...") o, en el ajuste,
        ///     "FALTANTE DE DINERO" / "SOBRANTE DE DINERO"; el comentario de la cajera es opcional.
        ///   - Si lleva prestación, se registra también en movimientos_prestaciones.
        /// Con las cajas bloqueadas en exclusivo: el efectivo disponible no cambia mientras se
        /// valida, y no se cruza con un cierre en curso.
        /// </summary>
        public async Task<MovimientoCajaResultadoDto> RegistrarAsync(MovimientoCajaCrearDto dto, int idUsuario)
        {
            var importe = dto.Importe!.Value;

            var motivo = await _detallesMovimiento.ObtenerPorIdAsync(dto.IdMotivo!.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró el motivo indicado.");
            var regla = Reglas.FirstOrDefault(r => r.Nombre == motivo.NombreDetalleMovimiento)
                ?? throw new ReglaNegocioException(
                    $"El motivo {motivo.NombreDetalleMovimiento} no se registra en esta pantalla " +
                    "(las cuotas se cobran desde Cuotas y las transferencias desde Transferencias).");

            var tipo = ResolverTipo(regla, dto.Tipo);
            var idEntidad = await ResolverEntidadAsync(regla, dto.IdEntidad);
            var prestacion = await ResolverPrestacionAsync(regla, idEntidad, dto.IdPrestacion);

            var metodoPago = await _metodosPago.ObtenerPorIdAsync(dto.IdMetodoPago!.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró el método de pago indicado.");
            // En esta pantalla el efectivo puede salir/entrar de la caja de la cajera (EFECTIVO) o
            // directamente de la CAJA FUERTE, que no afecta su cierre.
            var cuenta = await CuentaSegunMetodoPago.ResolverAsync(_cuentas, metodoPago, dto.IdCuenta, admiteCajaFuerte: true);
            var esEfectivo = cuenta.NombreCuenta == CuentaSegunMetodoPago.Efectivo;

            var observacion = ArmarObservacion(regla, tipo, prestacion, dto.Observacion);
            var fechaAnterior = ResolverFechaAnterior(regla, dto.Fecha);

            return await _unitOfWork.EjecutarEnTransaccionAsync(async () =>
            {
                // Exclusivo: además de lo de la caja, no se cruza con un cierre de mes en curso.
                await _cajasDiarias.BloquearCajasAsync();

                // El cierre anual bloquea todos los ajustes de ese año (decisión del usuario
                // 2026-12-04), igual que el mensual los de su mes.
                if (fechaAnterior.HasValue && await _cierres.ExisteCierreAnualAsync(fechaAnterior.Value.Year))
                    throw new ReglaNegocioException(
                        $"No se puede registrar el ajuste con fecha {fechaAnterior.Value.ToString("dd/MM/yyyy", CulturaAr)}: " +
                        $"el ejercicio {fechaAnterior.Value.Year} ya está cerrado.");

                if (fechaAnterior.HasValue
                    && await _cierres.ExisteCierreMensualAsync(fechaAnterior.Value.Month, fechaAnterior.Value.Year))
                    throw new ReglaNegocioException(
                        $"No se puede registrar el ajuste con fecha {fechaAnterior.Value.ToString("dd/MM/yyyy", CulturaAr)}: " +
                        $"{CierresContables.Periodo.Texto(fechaAnterior.Value.Month, fechaAnterior.Value.Year)} ya está cerrado.");

                var apertura = await _cajasDiarias.ObtenerCajaAbiertaAsync(idUsuario)
                    ?? throw new ReglaNegocioException("No tiene una caja abierta: debe abrir la caja antes de registrar un movimiento.");

                if (tipo == TipoEgreso && esEfectivo)
                {
                    var (_, _, _, disponible) = await EfectivoCaja.CalcularAsync(_caja, apertura, cuenta.Id_Cuenta);
                    if (importe > disponible)
                        throw new ReglaNegocioException(
                            $"No puede registrar un egreso de {Importe(importe)} en efectivo: según el sistema, " +
                            $"su caja N° {apertura.Nro_Caja} tiene {Importe(disponible)} en efectivo.");
                }

                // Caja fuerte y bancos: contra el saldo de la cuenta según el sistema (decisión del
                // usuario 2026-11-28: bloquear por seguridad).
                if (tipo == TipoEgreso && !esEfectivo)
                {
                    var saldoCuenta = await _cuentas.ObtenerSaldoAsync(cuenta.Id_Cuenta);
                    if (importe > saldoCuenta)
                        throw new ReglaNegocioException(
                            $"No puede registrar un egreso de {Importe(importe)} desde {cuenta.NombreCuenta}: " +
                            $"según el sistema tiene {Importe(saldoCuenta)}.");
                }

                var movimiento = new Caja
                {
                    Id_CajaDiaria = apertura.Id_CajaDiaria,
                    // Ajuste con fecha anterior: ese día a las 00:00 (no hay una hora real que registrar).
                    FechaHoraMov = fechaAnterior ?? DateTime.Now,
                    Tipo_Movimiento = tipo,
                    Id_Entidad = idEntidad,
                    Monto = importe,
                    Id_MetodoPago = metodoPago.Id_MetodoPago,
                    Id_Cuenta = cuenta.Id_Cuenta,
                    Id_Detmov = motivo.Id_Detmov,
                    Observacion = observacion
                };
                _caja.Agregar(movimiento);

                // EF completa el Id_Movimiento del vínculo al insertar el movimiento.
                if (prestacion is not null)
                    _movimientosPrestaciones.Agregar(new MovimientoPrestacion
                    {
                        Caja = movimiento,
                        Id_Prestacion = prestacion.Id_Prestacion
                    });

                await _unitOfWork.GuardarCambiosAsync();

                return new MovimientoCajaResultadoDto
                {
                    Mensaje = "El movimiento fue registrado correctamente.",
                    IdMovimiento = movimiento.Id_Movimiento,
                    NroCaja = apertura.Nro_Caja,
                    FechaHora = movimiento.FechaHoraMov,
                    Tipo = tipo,
                    Motivo = regla.Nombre,
                    IdEntidad = idEntidad,
                    Prestacion = prestacion?.NombrePrestacion,
                    Importe = importe,
                    Cuenta = cuenta.NombreCuenta,
                    Observacion = observacion
                };
            });
        }

        public async Task<byte[]> GenerarComprobanteAsync(int idMovimiento)
        {
            var comprobante = await _caja.ObtenerComprobanteMovimientoAsync(idMovimiento, NombresMotivos)
                ?? throw new RecursoNoEncontradoException(
                    "No se encontró el movimiento indicado (las cuotas y las transferencias tienen su propio comprobante).");

            return _comprobantePdf.Generar(comprobante);
        }

        /// <summary>
        /// Fecha del movimiento cuando es ANTERIOR a hoy; null si no se envió o es hoy (entonces se
        /// usa la fecha y hora actuales). Solo el ajuste admite fecha, sin ser futura y hasta
        /// dentro de los últimos <see cref="FechaAjuste.DiasHabiles"/> días hábiles contando hoy. Que el mes no esté
        /// cerrado se controla dentro de la transacción, con el bloqueo tomado.
        /// </summary>
        private static DateTime? ResolverFechaAnterior(ReglaMotivo regla, DateTime? fechaEnviada)
        {
            if (!fechaEnviada.HasValue)
                return null;

            if (regla.Nombre != MotivoAjuste)
                throw new ReglaNegocioException(
                    $"El motivo {regla.Nombre} no admite fecha: se registra con la fecha y hora actuales.");

            var fecha = fechaEnviada.Value.Date;
            var hoy = DateTime.Today;

            if (fecha > hoy)
                throw new ReglaNegocioException("La fecha del ajuste no puede ser posterior a hoy.");

            var minima = FechaAjuste.FechaMinima(hoy);
            if (fecha < minima)
                throw new ReglaNegocioException(
                    $"La fecha del ajuste tiene que estar dentro de los últimos {FechaAjuste.DiasHabiles} días hábiles (contando hoy): " +
                    $"la más antigua permitida es el {minima.ToString("dd/MM/yyyy", CulturaAr)}.");

            return fecha == hoy ? null : fecha;
        }

        /// <summary>El tipo lo fija el motivo; solo el ajuste lo elige (y ahí es obligatorio).</summary>
        private static string ResolverTipo(ReglaMotivo regla, string? tipoEnviado)
        {
            if (regla.TipoFijo is not null)
            {
                if (tipoEnviado is not null && tipoEnviado != regla.TipoFijo)
                    throw new ReglaNegocioException($"El motivo {regla.Nombre} es siempre {regla.TipoFijo}.");
                return regla.TipoFijo;
            }

            return tipoEnviado
                ?? throw new ReglaNegocioException(
                    $"Indique el tipo del {regla.Nombre}: INGRESO si sobra dinero o EGRESO si falta.");
        }

        /// <summary>Valida que la entidad sea la que acepta el motivo y devuelve su Id.</summary>
        private async Task<int> ResolverEntidadAsync(ReglaMotivo regla, int? idEntidad)
        {
            if (regla.Entidad == EntidadCentro)
            {
                var centro = await _entidades.ObtenerPorRazonSocialAsync(RazonSocialCentro)
                    ?? throw new ReglaNegocioException($"No está configurada la entidad '{RazonSocialCentro}'.");
                if (idEntidad.HasValue && idEntidad.Value != centro.Id_Entidad)
                    throw new ReglaNegocioException($"En el {regla.Nombre} la entidad es siempre el Centro: no se indica.");
                return centro.Id_Entidad;
            }

            if (!idEntidad.HasValue)
                throw new ReglaNegocioException("Debe seleccionar la entidad del movimiento.");

            if (!await _entidades.ExisteAsync(idEntidad.Value))
                throw new RecursoNoEncontradoException("No se encontró la entidad indicada.");

            var valida = regla.Entidad switch
            {
                EntidadColaborador => await _colaboradores.ObtenerPrestacionSiActivoAsync(idEntidad.Value) is not null,
                EntidadProveedor => await _proveedores.ObtenerPrestacionSiActivoAsync(idEntidad.Value) is not null,
                EntidadEmpleado => await _empleados.EsEmpleadoAsync(idEntidad.Value),
                _ => true // CUALQUIERA
            };

            if (!valida)
                throw new ReglaNegocioException(
                    $"Para {regla.Nombre} la entidad tiene que ser un {regla.Entidad.ToLower(CulturaAr)} activo.");

            return idEntidad.Value;
        }

        /// <summary>
        /// La prestación es la asignada al colaborador/proveedor: si no se envía se toma esa; si
        /// se envía, tiene que coincidir. Tiene que estar ACTIVA. Los motivos sin prestación no la aceptan.
        /// </summary>
        private async Task<Prestacion?> ResolverPrestacionAsync(ReglaMotivo regla, int idEntidad, int? idPrestacionEnviada)
        {
            if (!regla.LlevaPrestacion)
            {
                if (idPrestacionEnviada.HasValue)
                    throw new ReglaNegocioException($"El motivo {regla.Nombre} no lleva prestación.");
                return null;
            }

            var idAsignada = regla.Entidad == EntidadColaborador
                ? await _colaboradores.ObtenerPrestacionSiActivoAsync(idEntidad)
                : await _proveedores.ObtenerPrestacionSiActivoAsync(idEntidad);

            var prestacion = await _prestaciones.ObtenerAsync(idAsignada!.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró la prestación asignada a la entidad.");

            if (idPrestacionEnviada.HasValue && idPrestacionEnviada.Value != prestacion.Id_Prestacion)
                throw new ReglaNegocioException(
                    $"La prestación indicada no corresponde: la entidad tiene asignada {prestacion.NombrePrestacion}.");

            if (prestacion.Estado != PrestacionActiva)
                throw new ReglaNegocioException($"La prestación {prestacion.NombrePrestacion} no está activa.");

            return prestacion;
        }

        /// <summary>
        /// "PODOLOGÍA - COMENTARIO", "FALTANTE DE DINERO - COMENTARIO" o solo el comentario, en
        /// mayúsculas y recortada al largo de la columna. Null si no queda nada.
        /// </summary>
        private static string? ArmarObservacion(ReglaMotivo regla, string tipo, Prestacion? prestacion, string? comentario)
        {
            string? prefijo = regla.Entidad == EntidadCentro
                ? (tipo == TipoEgreso ? "FALTANTE DE DINERO" : "SOBRANTE DE DINERO")
                : prestacion?.NombrePrestacion;

            var texto = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim().ToUpper(CulturaAr);

            var observacion = (prefijo, texto) switch
            {
                (null, null) => null,
                (not null, null) => prefijo,
                (null, not null) => texto,
                _ => $"{prefijo} - {texto}"
            };

            return observacion is not null && observacion.Length > LargoMaximoObservacion
                ? observacion[..LargoMaximoObservacion]
                : observacion;
        }

        /// <summary>Importe en pesos con formato argentino: "$ 19.500,00".</summary>
        private static string Importe(decimal monto) => "$ " + monto.ToString("N2", CulturaAr);
    }
}
