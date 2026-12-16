using Microsoft.EntityFrameworkCore;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Socios.Infrastructure.Repositories
{
    public class CodeudorRepository : ICodeudorRepository
    {
        private readonly SociosDbContext _context;

        public CodeudorRepository(SociosDbContext context)
        {
            _context = context;
        }

        public async Task<Codeudor> AddAsync(Codeudor codeudor)
        {
            _context.Add(codeudor);
            await _context.SaveChangesAsync();
            return codeudor;
        }

        /// <summary>Marca la relación socio↔codeudor para ser insertada. NO guarda: eso lo hace la unidad de trabajo.</summary>
        public void Agregar(Codeudor codeudor)
        {
            _context.Add(codeudor);
        }

        /// <summary>Marca la relación socio↔codeudor para ser eliminada. NO guarda: eso lo hace la unidad de trabajo.</summary>
        public void Eliminar(Codeudor codeudor)
        {
            _context.Codeudores.Remove(codeudor);
        }

        public async Task<bool> EsCodeudorAsync(int idEntidad)
        {
            return await _context.Codeudores.AnyAsync(c => c.Id_EntidadCodeudor == idEntidad);
        }

        public async Task<CodeudorDetalleDto?> ObtenerDetalleAsync(int idEntidad)
        {
            var detalle = await _context.Entidades.AsNoTracking()
                .Where(e => e.Id_Entidad == idEntidad)
                .Select(e => new CodeudorDetalleDto
                {
                    IdEntidad = e.Id_Entidad,
                    Dni = e.Dni,
                    Nombre = e.Nombre,
                    Apellido = e.Apellido,
                    FechaNacimiento = e.Nacimiento,
                    Sexo = e.Sexo,
                    IdCiudad = e.Id_Ciudad,
                    Ciudad = e.Ciudad != null ? e.Ciudad.Nombre : null,
                    Calle = e.Calle,
                    Altura = e.Altura,
                    Observaciones = e.Observacion,
                    Telefonos = e.Contactos.Where(c => c.Tipo == "TELEFONO").Select(c => c.ContactoEntidad).ToList(),
                    Emails = e.Contactos.Where(c => c.Tipo == "MAIL").Select(c => c.ContactoEntidad).ToList()
                })
                .FirstOrDefaultAsync();

            if (detalle is null)
                return null;

            detalle.SociosAvalados = await (
                from c in _context.Codeudores.AsNoTracking()
                join s in _context.Socios on c.Id_Entidad equals s.Id_Entidad
                join e in _context.Entidades on c.Id_Entidad equals e.Id_Entidad
                where c.Id_EntidadCodeudor == idEntidad
                orderby e.Apellido, e.Nombre
                select new CodeudorSocioAvaladoDto
                {
                    IdSocio = s.Id_Socio,
                    IdEntidad = e.Id_Entidad,
                    Nombre = e.Nombre,
                    Apellido = e.Apellido
                })
                .ToListAsync();

            return detalle;
        }

        public async Task<List<CodeudorAsignadoDto>> ListarPorSocioAsync(int idEntidadSocio)
        {
            return await (
                from c in _context.Codeudores.AsNoTracking()
                join e in _context.Entidades on c.Id_EntidadCodeudor equals e.Id_Entidad
                where c.Id_Entidad == idEntidadSocio
                orderby e.Apellido, e.Nombre
                select new CodeudorAsignadoDto
                {
                    IdEntidad = e.Id_Entidad,
                    Dni = e.Dni,
                    Nombre = e.Nombre,
                    Apellido = e.Apellido
                })
                .ToListAsync();
        }

        public async Task<List<Codeudor>> ObtenerRelacionesPorSocioAsync(int idEntidadSocio)
        {
            return await _context.Codeudores
                .Where(c => c.Id_Entidad == idEntidadSocio)
                .ToListAsync();
        }

        public async Task DeleteAsync(int idEntidad, int idEntidadCodeudor)
        {
            var key = new { Id_Entidad_Codeudor = idEntidadCodeudor, Id_Entidad = idEntidad };
            var codeudor = await _context.Set<Codeudor>().FindAsync(idEntidadCodeudor, idEntidad);
            if (codeudor != null)
            {
                _context.Remove(codeudor);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Codeudor>> GetAllAsync()
        {
            return await _context.Set<Codeudor>().ToListAsync();
        }

        public async Task<Codeudor?> GetByIdAsync(int idEntidad, int idEntidadCodeudor)
        {
            return await _context.Set<Codeudor>().FindAsync(idEntidadCodeudor, idEntidad);
        }

        public async Task UpdateAsync(Codeudor codeudor)
        {
            _context.Update(codeudor);
            await _context.SaveChangesAsync();
        }
    }
}
