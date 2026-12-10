using Microsoft.EntityFrameworkCore;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;

namespace Socios.Infrastructure.Repositories
{
    public class AuditoriaImporteCuotaRepository : IAuditoriaImporteCuotaRepository
    {
        private const string ConceptoSepelio = "SEPELIO";

        private readonly SociosDbContext _context;

        public AuditoriaImporteCuotaRepository(SociosDbContext context)
        {
            _context = context;
        }

        public void Agregar(AuditoriaImporteCuota auditoria)
        {
            // Solo marca el registro para insertar. El guardado real lo dispara la unidad de trabajo,
            // en la misma transacción que el cambio del importe.
            _context.AuditoriasImporteCuota.Add(auditoria);
        }

        public async Task<List<AuditoriaImporteCuotaDto>> ListarAsync(AuditoriaImporteCuotaFiltroDto filtro)
        {
            // El plan sale de tipo_planes (relación 1 a 1 con las cuotas de sepelio); la cuota de
            // socio no tiene plan, por eso el join es izquierdo.
            var query =
                from a in _context.AuditoriasImporteCuota.AsNoTracking()
                join tc in _context.TiposCuotas on a.Id_TipoCuota equals tc.Id_TipoCuota
                join u in _context.Usuarios on a.Id_Usuario equals u.Id_Usuario
                join tp in _context.TiposPlan on tc.Id_TipoCuota equals tp.Id_TipoCuota into planes
                from tp in planes.DefaultIfEmpty()
                select new { a, tc, u, tp };

            if (!string.IsNullOrWhiteSpace(filtro.Concepto))
            {
                var concepto = filtro.Concepto.Trim().ToUpperInvariant();
                query = query.Where(x => x.tc.Concepto == concepto);
            }
            if (!string.IsNullOrWhiteSpace(filtro.Plan))
            {
                var plan = filtro.Plan.Trim().ToUpperInvariant();
                query = query.Where(x => x.tp != null && x.tp.Tipo_Plan == plan);
            }
            if (filtro.IdUsuario.HasValue)
            {
                var idUsuario = filtro.IdUsuario.Value;
                query = query.Where(x => x.a.Id_Usuario == idUsuario);
            }
            if (filtro.FechaDesde.HasValue)
            {
                var desde = filtro.FechaDesde.Value.Date;
                query = query.Where(x => x.a.FechaHora >= desde);
            }
            if (filtro.FechaHasta.HasValue)
            {
                var hastaExclusivo = filtro.FechaHasta.Value.Date.AddDays(1); // incluye todo el día "hasta"
                query = query.Where(x => x.a.FechaHora < hastaExclusivo);
            }

            return await query
                .OrderByDescending(x => x.a.FechaHora)
                .ThenByDescending(x => x.a.Id_Auditoria)
                .Select(x => new AuditoriaImporteCuotaDto
                {
                    IdAuditoria = x.a.Id_Auditoria,
                    FechaHora = x.a.FechaHora,
                    IdUsuario = x.u.Id_Usuario,
                    Usuario = x.u.UsuarioNombre,
                    IdTipoCuota = x.tc.Id_TipoCuota,
                    Concepto = x.tc.Concepto,
                    Plan = x.tp != null ? x.tp.Tipo_Plan : null,
                    // El tramo se identifica por Tiene_EdadTope (no por el número de tope, que puede
                    // haber cambiado después; esos cambios están en la auditoría del tope).
                    Tramo = x.tc.Concepto == ConceptoSepelio ? (x.tc.Tiene_EdadTope ? "HASTA" : "MAS DE") : null,
                    ImporteAnterior = x.a.ImporteAnterior,
                    ImporteNuevo = x.a.ImporteNuevo
                })
                .ToListAsync();
        }
    }
}
