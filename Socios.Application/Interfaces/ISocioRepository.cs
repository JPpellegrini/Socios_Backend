using Socios.Application.DTOs;
using Socios.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Socios.Application.Interfaces
{
    public interface ISocioRepository
    {
        Task<List<SocioListadoDto>> BuscarAsync(SocioFiltroDto filtro);

        /// <summary>
        /// Busca socios elegibles para asignarles un nicho: solo ACTIVOS y con sepelio ("SI").
        /// El texto (opcional) matchea, en un solo parámetro, por Nombre, Apellido o DNI.
        /// </summary>
        Task<List<SocioAsignableNichoDto>> BuscarAsignablesNichoAsync(string? busqueda);

        /// <summary>Trae todos los datos de un socio para visualizarlo, o null si no existe.</summary>
        Task<SocioDetalleDto?> ObtenerDetalleAsync(int idSocio);
        Task<int?> ObtenerIdEntidadAsync(int idSocio);

        /// <summary>
        /// Trae el socio (con su entidad asociada) trackeado por EF, para poder modificarlo.
        /// Devuelve null si no existe.
        /// </summary>
        Task<Socio?> ObtenerConEntidadAsync(int idSocio);

        /// <summary>Indica si la entidad indicada ya está registrada como socio.</summary>
        Task<bool> EsSocioAsync(int idEntidad);

        /// <summary>Indica si el socio de la entidad indicada tiene sepelio ("SI").</summary>
        Task<bool> TieneSepelioAsync(int idEntidad);

        /// <summary>
        /// Trae todos los socios ACTIVOS con los datos necesarios para generarles cuotas
        /// (entidad, sepelio, plan, nacimiento). Solo lectura.
        /// </summary>
        Task<List<SocioCuotaDto>> ObtenerActivosParaCuotasAsync();

        /// <summary>Marca el socio para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(Socio socio);

        // Nuevo método para informes
        Task<IEnumerable<SocioInformeDto>> GenerarInformeAsync(SocioInformeFiltroDto filtro);

        /// <summary>
        /// Socios que se dieron de alta y/o de baja entre dos fechas (ambas inclusive), una fila
        /// por socio, ordenadas por fecha del movimiento que muestra cada fila.
        /// </summary>
        Task<List<SocioMovimientoDto>> ObtenerMovimientosAsync(DateTime desde, DateTime hasta, bool incluirAltas, bool incluirBajas);

        /// <summary>
        /// Socios ACTIVOS que adeudan 'minimoMeses' meses o más: meses ANTERIORES al mes de 'hoy'
        /// con alguna cuota de SOCIO o de SEPELIO impaga (PENDIENTE o VENCIDA), sin importar su
        /// fecha de vencimiento. Las de nicho no cuentan. Ordenados por apellido y nombre.
        /// </summary>
        Task<List<SocioMorosoDto>> ListarMorososAsync(DateTime hoy, int minimoMeses);
    }
}
