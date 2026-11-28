using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;

namespace Socios.Infrastructure.Repositories
{
    public class MovimientoPrestacionRepository : IMovimientoPrestacionRepository
    {
        private readonly SociosDbContext _context;

        public MovimientoPrestacionRepository(SociosDbContext context)
        {
            _context = context;
        }

        public void Agregar(MovimientoPrestacion vinculo)
        {
            // Solo marca el vínculo para insertar. El guardado real lo dispara la unidad de trabajo.
            _context.MovimientoPrestaciones.Add(vinculo);
        }
    }
}
