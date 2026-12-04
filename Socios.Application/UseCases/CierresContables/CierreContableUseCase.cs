using System.Globalization;
using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.CierresContables
{
    /// <summary>
    /// Cierre de mes (decisiones del usuario 2026-12-04):
    ///   - Es MANUAL: el mes queda abierto hasta que alguien lo cierra, pasen los días que pasen.
    ///   - Cerrado el mes, no se pueden registrar más ajustes con fecha de ese mes (ver
    ///     MovimientoCajaUseCase: el ajuste es el único movimiento que admite fecha anterior).
    ///   - Requisitos: el mes terminó, no está cerrado, el mes anterior está cerrado (los meses
    ///     se cierran en orden) y no queda ninguna caja abierta desde ese mes o uno anterior.
    /// Solo inserta la fila del cierre: no genera movimientos ni saldos.
    /// </summary>
    public class CierreContableUseCase : ICierreContableUseCase
    {
        private const string TipoMensual = "MENSUAL";

        private static readonly CultureInfo CulturaAr = CultureInfo.GetCultureInfo("es-AR");

        private readonly ICierreContableRepository _cierres;
        private readonly IEstadoCajaDiariaRepository _cajasDiarias;
        private readonly IUnitOfWork _unitOfWork;

        public CierreContableUseCase(
            ICierreContableRepository cierres,
            IEstadoCajaDiariaRepository cajasDiarias,
            IUnitOfWork unitOfWork)
        {
            _cierres = cierres;
            _cajasDiarias = cajasDiarias;
            _unitOfWork = unitOfWork;
        }

        public async Task<CierreMensualResultadoDto> CerrarMesAsync(CierreMensualDto dto, int idUsuario)
        {
            var mes = dto.Mes!.Value;
            var anio = dto.Anio!.Value;
            var periodo = Periodo.Texto(mes, anio);

            var inicioMes = new DateTime(anio, mes, 1);
            var inicioMesSiguiente = inicioMes.AddMonths(1);

            if (inicioMesSiguiente > DateTime.Today)
                throw new ReglaNegocioException(
                    $"{periodo} todavía no terminó: se puede cerrar a partir del " +
                    $"{inicioMesSiguiente.ToString("dd/MM/yyyy", CulturaAr)}.");

            return await _unitOfWork.EjecutarEnTransaccionAsync(async () =>
            {
                // Exclusivo, como la apertura y el cierre de caja: no se cruza con un ajuste que se
                // está registrando (que podría caer en el mes que se cierra), ni con una apertura,
                // ni con otro cierre del mismo mes (doble clic).
                await _cajasDiarias.BloquearCajasAsync();

                if (await _cierres.ExisteCierreMensualAsync(mes, anio))
                    throw new ReglaNegocioException($"{periodo} ya está cerrado.");

                var ultimo = await _cierres.ObtenerUltimoCierreMensualAsync();
                if (ultimo is { Mes_Periodo: not null, Anio_Periodo: not null })
                {
                    var ultimoCerrado = new DateTime(ultimo.Anio_Periodo.Value, ultimo.Mes_Periodo.Value, 1);
                    var proximo = ultimoCerrado.AddMonths(1);
                    var textoUltimo = Periodo.Texto(ultimoCerrado.Month, ultimoCerrado.Year);

                    if (inicioMes < proximo)
                        throw new ReglaNegocioException(
                            $"No se puede cerrar {periodo}: es anterior al último mes cerrado ({textoUltimo}).");

                    if (inicioMes > proximo)
                        throw new ReglaNegocioException(
                            $"No se puede cerrar {periodo}: primero debe cerrar " +
                            $"{Periodo.Texto(proximo.Month, proximo.Year)} (el último mes cerrado es {textoUltimo}).");
                }

                var cajasAbiertas = await _cajasDiarias.ListarCajasAbiertasAntesDeAsync(inicioMesSiguiente);
                if (cajasAbiertas.Count > 0)
                {
                    var detalle = string.Join(", ", cajasAbiertas.Select(c =>
                        $"N° {c.Nro_Caja} de {c.Usuario.UsuarioNombre} (abierta el {c.FechaHora.ToString("dd/MM/yyyy", CulturaAr)})"));
                    throw new ReglaNegocioException(
                        $"No se puede cerrar {periodo}: hay cajas abiertas desde ese mes o antes: {detalle}. " +
                        "Deben cerrarse primero.");
                }

                var cierre = new CierreContable
                {
                    Tipo = TipoMensual,
                    Mes_Periodo = mes,
                    Anio_Periodo = anio,
                    Fechor = DateTime.Now,
                    Id_Usuario = idUsuario
                };
                _cierres.Agregar(cierre);

                await _unitOfWork.GuardarCambiosAsync();

                return new CierreMensualResultadoDto
                {
                    Mensaje = $"{periodo} fue cerrado correctamente.",
                    IdCierre = cierre.Id_Cierre,
                    MesPeriodo = mes,
                    Periodo = Periodo.NombreMes(mes),
                    AnioPeriodo = anio,
                    Fechor = cierre.Fechor
                };
            });
        }
    }
}
