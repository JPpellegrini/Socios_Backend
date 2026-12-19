using Microsoft.EntityFrameworkCore;
using Socios.Application.Interfaces;
using Socios.Application.Utilidades;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Socios.Infrastructure.Repositories
{
    public class ColaboradorRepository : IColaboradorRepository
    {
        private readonly SociosDbContext _context;

        public ColaboradorRepository(SociosDbContext context)
        {
            _context = context;
        }

        public async Task<Colaborador> AddAsync(Colaborador colaborador)
        {
            _context.Add(colaborador);
            await _context.SaveChangesAsync();
            return colaborador;
        }

        public async Task DeleteAsync(int idColaborador)
        {
            var item = await _context.Set<Colaborador>().FindAsync(idColaborador);
            if (item != null)
            {
                _context.Remove(item);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Colaborador>> GetAllAsync()
        {
            return await _context.Set<Colaborador>().Include(c => c.Prestacion).Include(c => c.Entidad).ToListAsync();
        }

        public async Task<Colaborador?> GetByIdAsync(int idColaborador)
        {
            return await _context.Set<Colaborador>().Include(c => c.Prestacion).Include(c => c.Entidad).FirstOrDefaultAsync(c => c.Id_Colaborador == idColaborador);
        }

        public async Task UpdateAsync(Colaborador colaborador)
        {
            _context.Update(colaborador);
            await _context.SaveChangesAsync();
        }

        public void AgregarEntidad(Entidad entidad) => _context.Entidades.Add(entidad);
        public void AgregarEntidadTipo(EntidadTipo entidadTipo) => _context.EntidadTipos.Add(entidadTipo);
        public void ActualizarEntidad(Entidad entidad) => _context.Entidades.Update(entidad);
        public void ActualizarEntidadTipo(EntidadTipo entidadTipo) => _context.EntidadTipos.Update(entidadTipo);
        public async Task<EntidadTipo?> ObtenerEntidadTipoAsync(int idEntidadTipo)
        {
            return await _context.EntidadTipos
                .Include(et => et.Entidad)
                .FirstOrDefaultAsync(et => et.Id_EntidadTipo == idEntidadTipo && et.Id_Tipo == 3);
        }

        public async Task<List<Colaborador>> BuscarAsync(string? busqueda)
        {
            // Colaboradores activos (EntidadTipo de tipo colaborador, Id_Tipo = 3, en estado ACTIVO),
            // con su entidad (identidad, domicilio y contactos) y el servicio que prestan.
            var query = _context.Colaboradores
                .Include(c => c.Prestacion)
                .Include(c => c.Entidad!).ThenInclude(e => e.Ciudad)
                .Include(c => c.Entidad!).ThenInclude(e => e.Contactos)
                .Where(c => _context.EntidadTipos.Any(et =>
                    et.Id_Entidad == c.Id_Entidad && et.Id_Tipo == 3 && et.Estado == "ACTIVO"));

            var colaboradores = await query.ToListAsync();

            var texto = busqueda?.Trim();
            if (string.IsNullOrEmpty(texto))
                return colaboradores;

            // El texto se compara en memoria, sin distinguir mayúsculas ni tildes ("Garcia" encuentra
            // "GARCÍA"): la base no ignora tildes sin la extensión unaccent y el padrón de
            // colaboradores activos es chico.
            // Cada palabra buscada tiene que aparecer en el nombre, el apellido o la razón social,
            // en cualquier orden: "Raúl Pérez", "Pérez, Raúl" y "Andrea Molina" (para ANDREA LAURA
            // MOLINA) encuentran al colaborador. La coma se toma como separador.
            var palabras = TextoBusqueda.ClaveComparacion(texto.Replace(',', ' '))
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // El DNI y el CUIT se guardan solo con dígitos: si el usuario escribe guiones o
            // puntos ("20-12345678-9"), se comparan únicamente los dígitos.
            var digitos = new string(texto.Where(char.IsDigit).ToArray());

            return colaboradores.Where(c =>
                    TextoBusqueda.ContieneTodas(
                        $"{c.Entidad!.Nombre} {c.Entidad.Apellido} {c.Entidad.RazonSocial}", palabras) ||
                    (digitos.Length > 0 && c.Entidad.Dni != null && c.Entidad.Dni.Contains(digitos)) ||
                    (digitos.Length > 0 && c.Entidad.CuitCuil != null && c.Entidad.CuitCuil.Contains(digitos)))
                .ToList();
        }

        public async Task RegistrarBajaAsync(EntidadBaja baja)
        {
            await _context.EntidadBajas.AddAsync(baja);
        }

        public void Agregar(Colaborador colaborador)
        {
            // Solo marca el colaborador para insertar. El guardado real lo dispara la unidad de trabajo.
            _context.Colaboradores.Add(colaborador);
        }


        public async Task<bool> EsColaboradorAsync(int idEntidad)
        {
            // Es colaborador si ya existe una fila en la tabla colaboradores para esa entidad.
            return await _context.Colaboradores.AnyAsync(c => c.Id_Entidad == idEntidad);
        }

        public async Task<int?> ObtenerPrestacionSiActivoAsync(int idEntidad)
        {
            // El estado del colaborador vive en entidad_tipos (Id_Tipo 3 = COLABORADOR).
            return await _context.Colaboradores
                .AsNoTracking()
                .Where(c => c.Id_Entidad == idEntidad
                            && _context.EntidadTipos.Any(et => et.Id_Entidad == idEntidad
                                                               && et.Id_Tipo == 3
                                                               && et.Estado == "ACTIVO"))
                .Select(c => (int?)c.Id_Prestacion)
                .FirstOrDefaultAsync();
        }

        public async Task<Colaborador?> ObtenerConEntidadPorEntidadAsync(int idEntidad)
        {
            // Se traen colaborador + entidad trackeados (sin AsNoTracking) para que el caso de uso
            // pueda modificar ambos y la unidad de trabajo confirme los cambios.
            return await _context.Colaboradores
                .Include(c => c.Entidad)
                .FirstOrDefaultAsync(c => c.Id_Entidad == idEntidad);
        }

    }
}
