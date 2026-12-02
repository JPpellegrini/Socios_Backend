using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Cuotas;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.ConfiguracionCuotas
{
    /// <summary>
    /// Casos de uso de la configuración de cuotas. Coordina QUÉ hay que hacer y delega el
    /// acceso a datos en el repositorio y la confirmación en la unidad de trabajo.
    /// </summary>
    public class ConfiguracionCuotaUseCase : IConfiguracionCuotaUseCase
    {
        private readonly ITipoCuotaRepository _tiposCuota;
        private readonly ITipoPlanRepository _tiposPlan;
        private readonly ISocioRepository _socios;
        private readonly IAuditoriaEdadTopeRepository _auditoriasEdadTope;
        private readonly IAuditoriaImporteCuotaRepository _auditoriasImporte;
        private readonly IUnitOfWork _unitOfWork;

        // Conceptos que este caso de uso maneja.
        private const string ConceptoSocio = "SOCIO";
        private const string ConceptoSepelio = "SEPELIO";
        private const string SepelioSi = "SI";

        public ConfiguracionCuotaUseCase(
            ITipoCuotaRepository tiposCuota,
            ITipoPlanRepository tiposPlan,
            ISocioRepository socios,
            IAuditoriaEdadTopeRepository auditoriasEdadTope,
            IAuditoriaImporteCuotaRepository auditoriasImporte,
            IUnitOfWork unitOfWork)
        {
            _tiposCuota = tiposCuota;
            _tiposPlan = tiposPlan;
            _socios = socios;
            _auditoriasEdadTope = auditoriasEdadTope;
            _auditoriasImporte = auditoriasImporte;
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Modifica el importe de la cuota del concepto SOCIO. Reglas:
        ///   - El tipo de cuota tiene que existir.
        ///   - Tiene que ser del concepto SOCIO (no se permite editar SEPELIO/NICHO acá,
        ///     porque esos dependen de planes y edad tope).
        /// Además, actualiza la fecha de última modificación.
        /// Auditoría: si el importe cambia, se registra en la misma transacción.
        /// </summary>
        public async Task ModificarImporteSocioAsync(ConfiguracionCuotaModificarDto dto, int idUsuario)
        {
            // Trackeado, para poder modificarlo y que la unidad de trabajo lo confirme.
            var tipoCuota = await _tiposCuota.ObtenerPorIdAsync(dto.Id_TipoCuota!.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró el tipo de cuota solicitado.");

            // Regla de negocio: este endpoint solo edita la cuota de SOCIO.
            if (tipoCuota.Concepto != ConceptoSocio)
                throw new ReglaNegocioException("Solo se puede modificar el importe de la cuota del concepto SOCIO.");

            var ahora = DateTime.Now;
            RegistrarCambioImporte(tipoCuota, dto.Importe!.Value, idUsuario, ahora);
            tipoCuota.Importe = dto.Importe!.Value;
            tipoCuota.Fecha_ultimamodif = ahora;

            // Cambio y auditoría se confirman juntos (una sola transacción).
            await _unitOfWork.GuardarCambiosAsync();
        }

        /// <summary>
        /// Modifica la cuota de SEPELIO "hasta el tope". Reglas:
        ///   - El tipo de cuota tiene que existir.
        ///   - Tiene que ser del concepto SEPELIO.
        ///   - Tiene que ser la cuota "hasta el tope" (Tiene_EdadTope = true): la cuota
        ///     "más de" no tiene tope propio y se edita por su propio endpoint.
        ///   - El tope de edad tiene que estar entre 55 y 85 años (lo valida el DTO).
        ///   - El importe no puede superar al de la cuota "más de" del mismo plan.
        /// Cambia el importe (en tipo_cuotas) y el tope de edad (en el plan asociado, en
        /// tipo_planes), y actualiza la fecha de última modificación. Todo en una sola
        /// transacción.
        ///
        /// El tope se guarda una sola vez acá: la cuota "más de" del mismo plan lo hereda,
        /// así que este cambio también corre la frontera que muestra el "MAS DE n".
        /// Antes de guardar, el cliente puede ver el impacto con <see cref="SimularSepelioHastaAsync"/>.
        ///
        /// Auditoría: el tope y el importe se auditan por separado (auditoria_edad_tope y
        /// auditoria_importe_cuota). Cada uno se registra solo si cambió de verdad, con fecha y
        /// hora, usuario, valor anterior y valor nuevo, en la misma transacción que el cambio.
        /// </summary>
        public async Task ModificarSepelioHastaAsync(SepelioHastaModificarDto dto, int idUsuario)
        {
            // Trackeado, para poder modificarlo y que la unidad de trabajo lo confirme.
            var tipoCuota = await ObtenerCuotaSepelioAsync(dto.Id_TipoCuota!.Value, conTope: true);
            var (_, masDe) = await ObtenerTramosDelPlanAsync(tipoCuota.Id_TipoCuota);
            ValidarCoherenciaImportes(dto.Importe!.Value, masDe.TipoCuota.Importe);

            // El tope vive en el plan asociado a esta cuota (relación 1 a 1).
            var tipoPlan = await _tiposPlan.ObtenerPorTipoCuotaAsync(tipoCuota.Id_TipoCuota)
                ?? throw new InvalidOperationException("La cuota de sepelio no tiene un plan asociado.");

            var ahora = DateTime.Now;
            var topeAnterior = tipoPlan.EdadTope;
            var topeNuevo = dto.EdadTope!.Value;

            RegistrarCambioImporte(tipoCuota, dto.Importe!.Value, idUsuario, ahora);
            tipoCuota.Importe = dto.Importe!.Value;
            tipoCuota.Fecha_ultimamodif = ahora;
            tipoPlan.EdadTope = topeNuevo;

            // Auditoría del rango etario: solo si el tope cambió de verdad.
            if (topeAnterior != topeNuevo)
                _auditoriasEdadTope.Agregar(new AuditoriaEdadTope
                {
                    Id_TipoPlan = tipoPlan.Id_TipoPlan,
                    FechaHora = ahora,
                    Id_Usuario = idUsuario,
                    // El tramo "hasta" siempre tiene tope; el ?? cubre un dato inconsistente sin perder el registro.
                    EdadTopeAnterior = topeAnterior ?? 0,
                    EdadTopeNueva = topeNuevo
                });

            // Cambio y auditoría se confirman juntos (una sola transacción).
            await _unitOfWork.GuardarCambiosAsync();
        }

        /// <summary>Cambios del tope de edad registrados, del más reciente al más antiguo.</summary>
        public Task<List<AuditoriaEdadTopeDto>> ListarAuditoriaEdadTopeAsync(AuditoriaEdadTopeFiltroDto filtro) =>
            _auditoriasEdadTope.ListarAsync(filtro);

        /// <summary>Cambios de importe registrados, del más reciente al más antiguo.</summary>
        public Task<List<AuditoriaImporteCuotaDto>> ListarAuditoriaImporteCuotaAsync(AuditoriaImporteCuotaFiltroDto filtro) =>
            _auditoriasImporte.ListarAsync(filtro);

        /// <summary>
        /// Marca el registro de auditoría del importe si cambia (se llama ANTES de asignar el importe
        /// nuevo). Lo confirma la unidad de trabajo junto con el cambio.
        /// </summary>
        private void RegistrarCambioImporte(TipoCuota tipoCuota, decimal importeNuevo, int idUsuario, DateTime ahora)
        {
            if (tipoCuota.Importe == importeNuevo)
                return;

            _auditoriasImporte.Agregar(new AuditoriaImporteCuota
            {
                Id_TipoCuota = tipoCuota.Id_TipoCuota,
                FechaHora = ahora,
                Id_Usuario = idUsuario,
                ImporteAnterior = tipoCuota.Importe,
                ImporteNuevo = importeNuevo
            });
        }

        /// <summary>
        /// Simula el cambio de la cuota de SEPELIO "hasta el tope" (importe y tope) sin guardar
        /// nada: mismas validaciones que <see cref="ModificarSepelioHastaAsync"/> e impacto sobre
        /// los socios del plan.
        /// </summary>
        public async Task<SimulacionSepelioDto> SimularSepelioHastaAsync(SepelioHastaModificarDto dto)
        {
            var tipoCuota = await ObtenerCuotaSepelioAsync(dto.Id_TipoCuota!.Value, conTope: true);
            var (hasta, masDe) = await ObtenerTramosDelPlanAsync(tipoCuota.Id_TipoCuota);
            ValidarCoherenciaImportes(dto.Importe!.Value, masDe.TipoCuota.Importe);

            return await SimularAsync(hasta, masDe, dto.EdadTope!.Value, dto.Importe!.Value, masDe.TipoCuota.Importe);
        }

        /// <summary>
        /// Modifica la cuota de SEPELIO "más de" (sin tope propio). Reglas:
        ///   - El tipo de cuota tiene que existir.
        ///   - Tiene que ser del concepto SEPELIO.
        ///   - Tiene que ser la cuota "más de" (Tiene_EdadTope = false): la cuota "hasta el
        ///     tope" se edita por su propio endpoint (que además cambia la edad).
        /// Solo cambia el importe y actualiza la fecha de última modificación. La edad no se
        /// toca: va desde el tope de su cuota hermana hasta el infinito.
        /// El importe no puede ser menor al de la cuota "hasta el tope" del mismo plan.
        /// Auditoría: si el importe cambia, se registra en la misma transacción.
        /// </summary>
        public async Task ModificarSepelioMasDeAsync(SepelioMasDeModificarDto dto, int idUsuario)
        {
            // Trackeado, para poder modificarlo y que la unidad de trabajo lo confirme.
            var tipoCuota = await ObtenerCuotaSepelioAsync(dto.Id_TipoCuota!.Value, conTope: false);
            var (hasta, _) = await ObtenerTramosDelPlanAsync(tipoCuota.Id_TipoCuota);
            ValidarCoherenciaImportes(hasta.TipoCuota.Importe, dto.Importe!.Value);

            var ahora = DateTime.Now;
            RegistrarCambioImporte(tipoCuota, dto.Importe!.Value, idUsuario, ahora);
            tipoCuota.Importe = dto.Importe!.Value;
            tipoCuota.Fecha_ultimamodif = ahora;

            // Cambio y auditoría se confirman juntos (una sola transacción).
            await _unitOfWork.GuardarCambiosAsync();
        }

        /// <summary>
        /// Simula el cambio de importe de la cuota de SEPELIO "más de" sin guardar nada: mismas
        /// validaciones que <see cref="ModificarSepelioMasDeAsync"/> e impacto sobre los socios del
        /// plan (el tope no cambia, así que nadie cambia de tramo; cambia la recaudación).
        /// </summary>
        public async Task<SimulacionSepelioDto> SimularSepelioMasDeAsync(SepelioMasDeModificarDto dto)
        {
            var tipoCuota = await ObtenerCuotaSepelioAsync(dto.Id_TipoCuota!.Value, conTope: false);
            var (hasta, masDe) = await ObtenerTramosDelPlanAsync(tipoCuota.Id_TipoCuota);
            ValidarCoherenciaImportes(hasta.TipoCuota.Importe, dto.Importe!.Value);

            return await SimularAsync(hasta, masDe, hasta.EdadTope!.Value, hasta.TipoCuota.Importe, dto.Importe!.Value);
        }

        // ---------------------------------------------------------------- Auxiliares de sepelio

        /// <summary>
        /// Trae el tipo de cuota (trackeado) y valida que sea de SEPELIO y del tramo esperado:
        /// "hasta el tope" (conTope = true) o "más de" (conTope = false).
        /// </summary>
        private async Task<TipoCuota> ObtenerCuotaSepelioAsync(int idTipoCuota, bool conTope)
        {
            var tipoCuota = await _tiposCuota.ObtenerPorIdAsync(idTipoCuota)
                ?? throw new RecursoNoEncontradoException("No se encontró el tipo de cuota solicitado.");

            // Regla de negocio: estos endpoints solo trabajan con cuotas de SEPELIO...
            if (tipoCuota.Concepto != ConceptoSepelio)
                throw new ReglaNegocioException(conTope
                    ? "Solo se puede modificar el importe y el tope de cuotas del concepto SEPELIO."
                    : "Solo se puede modificar el importe de cuotas del concepto SEPELIO.");

            // ...y con el tramo que corresponde a cada endpoint.
            if (conTope && !tipoCuota.Tiene_EdadTope)
                throw new ReglaNegocioException("Esta es la cuota 'más de' (sin tope propio): se modifica por el endpoint que solo cambia el importe.");
            if (!conTope && tipoCuota.Tiene_EdadTope)
                throw new ReglaNegocioException("Esta es la cuota 'hasta el tope': se modifica por el endpoint que también cambia la edad.");

            return tipoCuota;
        }

        /// <summary>
        /// Los dos tramos ("hasta" y "más de") del plan al que pertenece el tipo de cuota, con su
        /// tipo de cuota incluido.
        /// </summary>
        private async Task<(TipoPlan Hasta, TipoPlan MasDe)> ObtenerTramosDelPlanAsync(int idTipoCuota)
        {
            var planes = await _tiposPlan.ObtenerSepelioAsync();
            var propio = planes.FirstOrDefault(p => p.Id_TipoCuota == idTipoCuota)
                ?? throw new InvalidOperationException("La cuota de sepelio no tiene un plan asociado.");

            var delPlan = planes.Where(p => p.Tipo_Plan == propio.Tipo_Plan).ToList();
            var hasta = delPlan.FirstOrDefault(p => p.EdadTope.HasValue);
            var masDe = delPlan.FirstOrDefault(p => !p.EdadTope.HasValue);
            if (hasta is null || masDe is null)
                throw new ReglaNegocioException($"El plan '{propio.Tipo_Plan}' no tiene la configuración de sepelio completa (tramos hasta / más de).");

            return (hasta, masDe);
        }

        /// <summary>
        /// Regla de negocio: la cuota "más de" siempre tiene que ser igual o mayor que la
        /// "hasta el tope" del mismo plan.
        /// </summary>
        private static void ValidarCoherenciaImportes(decimal importeHasta, decimal importeMasDe)
        {
            if (importeMasDe < importeHasta)
            {
                // Formato argentino fijo, sin depender de la configuración regional del servidor.
                var ar = new System.Globalization.CultureInfo("es-AR");
                throw new ReglaNegocioException(
                    $"La cuota 'más de' ($ {importeMasDe.ToString("N2", ar)}) no puede ser menor que la cuota " +
                    $"'hasta el tope' ($ {importeHasta.ToString("N2", ar)}) del mismo plan.");
            }
        }

        /// <summary>
        /// Impacto del cambio sobre los socios ACTIVOS con sepelio del plan, a hoy. Usa la misma
        /// población (ObtenerActivosParaCuotasAsync) y las mismas reglas de edad y tramo
        /// (<see cref="TramoSepelio"/>) que la generación de cuotas.
        /// </summary>
        private async Task<SimulacionSepelioDto> SimularAsync(TipoPlan hasta, TipoPlan masDe,
            int topeNuevo, decimal importeHastaNuevo, decimal importeMasDeNuevo)
        {
            var hoy = DateTime.Today;
            var plan = hasta.Tipo_Plan;
            var topeActual = hasta.EdadTope!.Value;

            // Mismo criterio que la generación: sepelio "SI" sin distinguir mayúsculas y plan normalizado.
            var sociosDelPlan = (await _socios.ObtenerActivosParaCuotasAsync())
                .Where(s => string.Equals(s.Sepelio, SepelioSi, StringComparison.OrdinalIgnoreCase)
                            && s.Plan?.Trim().ToUpperInvariant() == plan)
                .ToList();

            var resultado = new SimulacionSepelioDto
            {
                Plan = plan,
                TopeActual = topeActual,
                TopeNuevo = topeNuevo,
                ImporteHastaActual = hasta.TipoCuota.Importe,
                ImporteHastaNuevo = importeHastaNuevo,
                ImporteMasDeActual = masDe.TipoCuota.Importe,
                ImporteMasDeNuevo = importeMasDeNuevo,
                SociosSinNacimiento = sociosDelPlan.Count(s => s.Nacimiento is null)
            };

            foreach (var socio in sociosDelPlan.Where(s => s.Nacimiento is not null))
            {
                var edad = TramoSepelio.CalcularEdad(socio.Nacimiento!.Value, hoy);
                var hastaActual = TramoSepelio.CorrespondeHasta(edad, topeActual);
                var hastaNuevo = TramoSepelio.CorrespondeHasta(edad, topeNuevo);

                resultado.SociosDelPlan++;
                if (hastaActual) resultado.SociosHastaActual++; else resultado.SociosMasDeActual++;
                if (hastaNuevo) resultado.SociosHastaNuevo++; else resultado.SociosMasDeNuevo++;

                resultado.RecaudacionMensualActual += hastaActual ? resultado.ImporteHastaActual : resultado.ImporteMasDeActual;
                resultado.RecaudacionMensualNueva += hastaNuevo ? importeHastaNuevo : importeMasDeNuevo;

                if (hastaActual != hastaNuevo)
                    resultado.CambiosDeTramo.Add(new SocioCambioTramoDto
                    {
                        IdSocio = socio.IdSocio,
                        Edad = edad,
                        TramoActual = hastaActual ? SimulacionSepelioDto.TramoHasta : SimulacionSepelioDto.TramoMasDe,
                        TramoNuevo = hastaNuevo ? SimulacionSepelioDto.TramoHasta : SimulacionSepelioDto.TramoMasDe
                    });
            }

            resultado.CambiosDeTramo = resultado.CambiosDeTramo.OrderBy(c => c.Edad).ThenBy(c => c.IdSocio).ToList();
            return resultado;
        }
    }
}
