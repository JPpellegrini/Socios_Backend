using Microsoft.EntityFrameworkCore;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;

namespace Socios.Infrastructure.Repositories
{
    public class CierreContableRepository : ICierreContableRepository
    {
        private const string TipoMensual = "MENSUAL";
        private const string TipoAnual = "ANUAL";

        private readonly SociosDbContext _context;

        public CierreContableRepository(SociosDbContext context)
        {
            _context = context;
        }

        public async Task<List<CierreContableListadoDto>> BuscarAsync(CierreContableFiltroDto filtro)
        {
            var query = _context.CierresContables.AsNoTracking();

            if (filtro.FechaDesde.HasValue)
            {
                var desde = filtro.FechaDesde.Value.Date;
                query = query.Where(c => c.Fechor >= desde);
            }

            if (filtro.FechaHasta.HasValue)
            {
                var hastaExclusivo = filtro.FechaHasta.Value.Date.AddDays(1); // incluye todo el día "hasta"
                query = query.Where(c => c.Fechor < hastaExclusivo);
            }

            return await query
                .OrderByDescending(c => c.Fechor)
                .ThenByDescending(c => c.Id_Cierre)
                .Select(c => new CierreContableListadoDto
                {
                    IdCierre = c.Id_Cierre,
                    Tipo = c.Tipo,
                    MesPeriodo = c.Mes_Periodo,
                    AnioPeriodo = c.Anio_Periodo,
                    Fechor = c.Fechor,
                    IdUsuario = c.Id_Usuario,
                    Usuario = c.Usuario.UsuarioNombre
                })
                .ToListAsync();
        }

        public async Task<bool> ExisteCierreMensualAsync(int mes, int anio)
        {
            return await _context.CierresContables
                .AnyAsync(c => c.Tipo == TipoMensual && c.Mes_Periodo == mes && c.Anio_Periodo == anio);
        }

        public async Task<CierreContable?> ObtenerUltimoCierreMensualAsync()
        {
            return await _context.CierresContables
                .AsNoTracking()
                .Where(c => c.Tipo == TipoMensual)
                .OrderByDescending(c => c.Anio_Periodo)
                .ThenByDescending(c => c.Mes_Periodo)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> ExisteCierreAnualAsync(int anio)
        {
            return await _context.CierresContables
                .AnyAsync(c => c.Tipo == TipoAnual && c.Anio_Periodo == anio);
        }

        public async Task<CierreContable?> ObtenerUltimoCierreAnualAsync()
        {
            return await _context.CierresContables
                .AsNoTracking()
                .Where(c => c.Tipo == TipoAnual)
                .OrderByDescending(c => c.Anio_Periodo)
                .FirstOrDefaultAsync();
        }

        public void Agregar(CierreContable cierre)
        {
            _context.CierresContables.Add(cierre);
        }
    }
}
