using Microsoft.EntityFrameworkCore;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;

namespace Socios.Infrastructure.Repositories
{
    public class AuditoriaEdadTopeRepository : IAuditoriaEdadTopeRepository
    {
        private readonly SociosDbContext _context;

        public AuditoriaEdadTopeRepository(SociosDbContext context)
        {
            _context = context;
        }

        public void Agregar(AuditoriaEdadTope auditoria)
        {
            // Solo marca el registro para insertar. El guardado real lo dispara la unidad de trabajo,
            // en la misma transacción que el cambio del tope.
            _context.AuditoriasEdadTope.Add(auditoria);
        }

        public async Task<List<AuditoriaEdadTopeDto>> ListarAsync(AuditoriaEdadTopeFiltroDto filtro)
        {
            var query =
                from a in _context.AuditoriasEdadTope.AsNoTracking()
                join tp in _context.TiposPlan on a.Id_TipoPlan equals tp.Id_TipoPlan
                join u in _context.Usuarios on a.Id_Usuario equals u.Id_Usuario
                select new { a, tp, u };

            if (!string.IsNullOrWhiteSpace(filtro.Plan))
            {
                var plan = filtro.Plan.Trim().ToUpperInvariant();
                query = query.Where(x => x.tp.Tipo_Plan == plan);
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
                .Select(x => new AuditoriaEdadTopeDto
                {
                    IdAuditoria = x.a.Id_Auditoria,
                    FechaHora = x.a.FechaHora,
                    IdUsuario = x.u.Id_Usuario,
                    Usuario = x.u.UsuarioNombre,
                    Plan = x.tp.Tipo_Plan,
                    EdadTopeAnterior = x.a.EdadTopeAnterior,
                    EdadTopeNueva = x.a.EdadTopeNueva
                })
                .ToListAsync();
        }
    }
}
