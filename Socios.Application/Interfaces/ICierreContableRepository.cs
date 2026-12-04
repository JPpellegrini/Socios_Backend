using Socios.Application.DTOs;
using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    public interface ICierreContableRepository
    {
        /// <summary>
        /// Cierres contables (mensuales y anuales) para la grilla de consulta, filtrados por la
        /// fecha en que se ejecutaron (ambas inclusive; null = sin límite de ese lado), del más
        /// reciente al más antiguo. Solo lectura.
        /// </summary>
        Task<List<CierreContableListadoDto>> BuscarAsync(CierreContableFiltroDto filtro);

        /// <summary>True si el mes indicado ya tiene un cierre MENSUAL.</summary>
        Task<bool> ExisteCierreMensualAsync(int mes, int anio);

        /// <summary>El cierre MENSUAL del período más reciente (por año y mes). Null si no hay ninguno.</summary>
        Task<CierreContable?> ObtenerUltimoCierreMensualAsync();

        /// <summary>True si el año indicado ya tiene un cierre ANUAL.</summary>
        Task<bool> ExisteCierreAnualAsync(int anio);

        /// <summary>El cierre ANUAL del año más reciente. Null si no hay ninguno.</summary>
        Task<CierreContable?> ObtenerUltimoCierreAnualAsync();

        /// <summary>Marca el cierre para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(CierreContable cierre);
    }
}
