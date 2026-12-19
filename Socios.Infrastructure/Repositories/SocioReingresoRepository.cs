using Microsoft.EntityFrameworkCore;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;

namespace Socios.Infrastructure.Repositories
{
    public class SocioReingresoRepository : ISocioReingresoRepository
    {
        private readonly SociosDbContext _context;

        public SocioReingresoRepository(SociosDbContext context)
        {
            _context = context;
        }

        public async Task<bool> ExisteAsync(int idEntidad)
        {
            return await _context.SocioReingresos.AnyAsync(r => r.Id_Entidad == idEntidad);
        }

        public void Agregar(SocioReingreso reingreso)
        {
            _context.SocioReingresos.Add(reingreso);
        }
    }
}
