using Socios.Application.DTOs;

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
    }
}
