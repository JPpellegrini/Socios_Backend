using Microsoft.EntityFrameworkCore;
using Socios.Application.DTOs;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;
using Socios.Infrastructure.Context;

namespace Socios.Infrastructure.Repositories
{
    public class CuotaRepository : ICuotaRepository
    {
        private readonly SociosDbContext _context;

        public CuotaRepository(SociosDbContext context)
        {
            _context = context;
        }

        public async Task<List<CuotaListadoDto>> BuscarAsync(CuotaFiltroDto filtro)
        {
            // La cuota apunta a Id_Entidad; para mostrar el Id del socio y sus datos
            // (Nombre/Apellido/DNI) cruzamos por esa entidad. Join interno con socios:
            // solo se listan cuotas de entidades que son socios (todas las cuotas lo son).
            var query =
                from c in _context.Cuotas
                join s in _context.Socios on c.Id_Entidad equals s.Id_Entidad
                join e in _context.Entidades on c.Id_Entidad equals e.Id_Entidad
                join tc in _context.TiposCuotas on c.Id_TipoCuota equals tc.Id_TipoCuota
                select new { c, s, e, tc };

            // Campo único de socio: matchea por Nombre, Apellido o DNI (ILIKE = case-insensitive).
            var busqueda = filtro.Busqueda?.Trim();
            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var patron = $"%{busqueda}%";
                query = query.Where(x =>
                    (x.e.Nombre != null && EF.Functions.ILike(x.e.Nombre, patron)) ||
                    (x.e.Apellido != null && EF.Functions.ILike(x.e.Apellido, patron)) ||
                    (x.e.Dni != null && EF.Functions.ILike(x.e.Dni, patron)));
            }

            // Filtro por tipo de cuota (concepto). El DTO valida los valores permitidos
            // ([AllowedValues]); acá "TODOS" o vacío no filtra. El resto matchea directo
            // contra el concepto guardado (SOCIO/SEPELIO/NICHO).
            var tipoCuota = filtro.TipoCuota?.Trim();
            if (!string.IsNullOrWhiteSpace(tipoCuota) && tipoCuota != "TODOS")
            {
                query = query.Where(x => x.tc.Concepto == tipoCuota);
            }

            // Filtro por estado. El DTO valida los valores permitidos ([AllowedValues]);
            // acá "TODAS" o vacío no filtra.
            // El estado VENCIDA no lo asigna ningún proceso: una cuota está vencida si sigue
            // PENDIENTE y su fecha de vencimiento ya pasó (la que vence hoy todavía no). Por eso
            // PENDIENTE y VENCIDA se separan por fecha y cada cuota cae en un solo filtro.
            // Misma regla que MontoCuotaACobrar.EstaVencida (la que usan el cobro, el estado de
            // cuenta y el reporte de deudas): si cambia, cambiar las dos.
            var estado = filtro.Estado?.Trim();
            var hoy = DateTime.Today;
            if (estado == "VENCIDA")
            {
                query = query.Where(x => x.c.Estado == "VENCIDA"
                    || (x.c.Estado == "PENDIENTE" && x.c.FechaVencimiento < hoy));
            }
            else if (estado == "PENDIENTE")
            {
                query = query.Where(x => x.c.Estado == "PENDIENTE" && x.c.FechaVencimiento >= hoy);
            }
            else if (!string.IsNullOrWhiteSpace(estado) && estado != "TODAS")
            {
                // PAGADO / ANULADA: directo contra el literal guardado.
                query = query.Where(x => x.c.Estado == estado);
            }

            // Rango por fecha de vencimiento, ambos extremos inclusive. Se toma solo el día (sin
            // hora ni zona horaria): FechaVencimiento es una columna "date".
            if (filtro.FechaDesde.HasValue)
            {
                var desde = DateTime.SpecifyKind(filtro.FechaDesde.Value.Date, DateTimeKind.Unspecified);
                query = query.Where(x => x.c.FechaVencimiento >= desde);
            }

            if (filtro.FechaHasta.HasValue)
            {
                var hasta = DateTime.SpecifyKind(filtro.FechaHasta.Value.Date, DateTimeKind.Unspecified);
                query = query.Where(x => x.c.FechaVencimiento <= hasta);
            }

            // Filtro por cobrador del socio (SI / NO). "TODOS" o vacío no filtra.
            var cobrador = filtro.Cobrador?.Trim();
            if (!string.IsNullOrWhiteSpace(cobrador) && cobrador != "TODOS")
            {
                query = query.Where(x => x.s.Cobrador == cobrador);
            }

            return await query
                .OrderBy(x => x.e.Apellido)
                .ThenBy(x => x.e.Nombre)
                .ThenByDescending(x => x.c.Anio_Periodo)
                .ThenByDescending(x => x.c.Mes_Periodo)
                .Select(x => new CuotaListadoDto
                {
                    IdCuota = x.c.Id_Deuda,
                    IdSocio = x.s.Id_Socio,
                    Nombre = x.e.Nombre,
                    Apellido = x.e.Apellido,
                    Documento = x.e.Dni,
                    TipoCuota = x.tc.Concepto,
                    Mes = x.c.Mes_Periodo,
                    Anio = x.c.Anio_Periodo,
                    Monto = x.c.Monto,
                    FechaVencimiento = x.c.FechaVencimiento,
                    // Una pendiente con la fecha de vencimiento pasada se muestra como VENCIDA
                    // (en la base sigue PENDIENTE), coherente con el filtro de arriba.
                    Estado = x.c.Estado == "PENDIENTE" && x.c.FechaVencimiento < hoy ? "VENCIDA" : x.c.Estado
                })
                .ToListAsync();
        }

        public async Task<List<CuotaClaveDto>> ObtenerClavesPeriodoAsync(int idEntidad, int desdeClave, int hastaClave)
        {
            // Clave comparable año*100 + mes, para filtrar el rango (año, mes) con una
            // sola condición ordenable. Se trae concepto (vía tipo de cuota) + mes + año.
            // Las anuladas no cuentan: anular una cuota permite volver a generarla.
            return await (
                from c in _context.Cuotas
                join tc in _context.TiposCuotas on c.Id_TipoCuota equals tc.Id_TipoCuota
                where c.Id_Entidad == idEntidad
                    && c.Estado != "ANULADA"
                    && (c.Anio_Periodo * 100 + c.Mes_Periodo) >= desdeClave
                    && (c.Anio_Periodo * 100 + c.Mes_Periodo) <= hastaClave
                select new CuotaClaveDto
                {
                    IdEntidad = c.Id_Entidad,
                    Concepto = tc.Concepto,
                    Mes = c.Mes_Periodo,
                    Anio = c.Anio_Periodo
                }
            ).ToListAsync();
        }

        public async Task<List<CuotaClaveDto>> ObtenerClavesMesAsync(int mes, int anio)
        {
            // Una sola consulta para todos los socios del mes (evita una consulta por socio).
            // Las anuladas no cuentan: anular una cuota permite volver a generarla.
            return await (
                from c in _context.Cuotas
                join tc in _context.TiposCuotas on c.Id_TipoCuota equals tc.Id_TipoCuota
                where c.Mes_Periodo == mes
                    && c.Anio_Periodo == anio
                    && c.Estado != "ANULADA"
                select new CuotaClaveDto
                {
                    IdEntidad = c.Id_Entidad,
                    Concepto = tc.Concepto,
                    Mes = c.Mes_Periodo,
                    Anio = c.Anio_Periodo
                }
            ).ToListAsync();
        }

        public void Agregar(Cuota cuota)
        {
            // Solo marca la cuota para insertar. El guardado real lo dispara la unidad de trabajo.
            _context.Cuotas.Add(cuota);
        }

        public async Task<Cuota?> ObtenerPorIdAsync(int idDeuda)
        {
            // Trackeado (sin AsNoTracking) para que el caso de uso pueda anularla y la
            // unidad de trabajo confirme el cambio. Se incluye el tipo de cuota para
            // conocer el concepto (NICHO dispara la anulación en cascada).
            return await _context.Cuotas
                .Include(c => c.TipoCuota)
                .FirstOrDefaultAsync(c => c.Id_Deuda == idDeuda);
        }

        public async Task<List<CuotaComprobanteDto>> ObtenerParaComprobanteAsync(IReadOnlyCollection<int> idsCuota)
        {
            // La cuota apunta a la entidad; de ahí salen el socio (Id, plan) y sus datos
            // personales. La ciudad va con LEFT JOIN para no perder el comprobante si falta.
            // El nicho del socio (uno solo por regla de negocio) se trae como "sector-número".
            return await (
                from c in _context.Cuotas
                join tc in _context.TiposCuotas on c.Id_TipoCuota equals tc.Id_TipoCuota
                join s in _context.Socios on c.Id_Entidad equals s.Id_Entidad
                join e in _context.Entidades on c.Id_Entidad equals e.Id_Entidad
                join ci in _context.Ciudades on e.Id_Ciudad equals ci.Id_Ciudad into ciudades
                from ci in ciudades.DefaultIfEmpty()
                where idsCuota.Contains(c.Id_Deuda)
                select new CuotaComprobanteDto
                {
                    IdCuota = c.Id_Deuda,
                    IdSocio = s.Id_Socio,
                    Apellido = e.Apellido,
                    Nombre = e.Nombre,
                    Calle = e.Calle,
                    Altura = e.Altura,
                    Ciudad = ci != null ? ci.Nombre : null,
                    Plan = s.Plan,
                    Concepto = tc.Concepto,
                    Mes = c.Mes_Periodo,
                    Anio = c.Anio_Periodo,
                    Monto = c.Monto,
                    FechaVencimiento = c.FechaVencimiento,
                    Estado = c.Estado,
                    Nicho = _context.Nichos
                        .Where(n => n.Id_Entidad == c.Id_Entidad)
                        .Select(n => n.Sector + "-" + n.NroNicho)
                        .FirstOrDefault()
                }
            ).AsNoTracking().ToListAsync();
        }

        public async Task<Cuota?> ObtenerParaPagoAsync(int idDeuda)
        {
            // FOR UPDATE bloquea la fila hasta que termine la transacción en curso: un segundo
            // cobro de la misma cuota queda esperando y, al seguir, ya la ve PAGADA.
            // Se materializa sin componer la consulta para que EF envíe el SQL tal cual.
            var cuotas = await _context.Cuotas
                .FromSqlInterpolated($"SELECT * FROM cuotas WHERE \"Id_Deuda\" = {idDeuda} FOR UPDATE")
                .ToListAsync();

            return cuotas.FirstOrDefault();
        }

        public async Task<Cuota?> ObtenerAdeudadaDelPeriodoAsync(int idEntidad, int mes, int anio, string concepto, bool bloquear)
        {
            Cuota? cuota;
            if (bloquear)
            {
                // Igual que el cobro: SQL sin componer para que el FOR UPDATE llegue tal cual.
                var cuotas = await _context.Cuotas
                    .FromSqlInterpolated($@"SELECT c.* FROM cuotas c
                        JOIN tipo_cuotas tc ON tc.""Id_TipoCuota"" = c.""Id_TipoCuota""
                        WHERE c.""Id_Entidad"" = {idEntidad} AND c.""Mes_Periodo"" = {mes}
                          AND c.""Anio_Periodo"" = {anio} AND tc.""Concepto"" = {concepto}
                          AND c.""Estado"" IN ('PENDIENTE', 'VENCIDA')
                        ORDER BY c.""Id_Deuda""
                        FOR UPDATE OF c")
                    .ToListAsync();
                cuota = cuotas.FirstOrDefault();
            }
            else
            {
                cuota = await (
                    from c in _context.Cuotas
                    join tc in _context.TiposCuotas on c.Id_TipoCuota equals tc.Id_TipoCuota
                    where c.Id_Entidad == idEntidad && c.Mes_Periodo == mes && c.Anio_Periodo == anio
                        && tc.Concepto == concepto
                        && (c.Estado == "PENDIENTE" || c.Estado == "VENCIDA")
                    orderby c.Id_Deuda
                    select c
                ).FirstOrDefaultAsync();
            }

            // Trackeada: EF completa la navegación TipoCuota al cargar su tipo.
            if (cuota is not null)
                await _context.TiposCuotas.Where(t => t.Id_TipoCuota == cuota.Id_TipoCuota).LoadAsync();

            return cuota;
        }

        public async Task<List<Cuota>> ObtenerAdeudadasSocioSepelioAsync(int idEntidad, bool bloquear)
        {
            List<Cuota> cuotas;
            if (bloquear)
            {
                // Igual que el cobro: SQL sin componer para que el FOR UPDATE llegue tal cual.
                cuotas = await _context.Cuotas
                    .FromSqlInterpolated($@"SELECT c.* FROM cuotas c
                        JOIN tipo_cuotas tc ON tc.""Id_TipoCuota"" = c.""Id_TipoCuota""
                        WHERE c.""Id_Entidad"" = {idEntidad}
                          AND c.""Estado"" IN ('PENDIENTE', 'VENCIDA')
                          AND tc.""Concepto"" IN ('SOCIO', 'SEPELIO')
                        FOR UPDATE OF c")
                    .ToListAsync();
            }
            else
            {
                cuotas = await (
                    from c in _context.Cuotas
                    join tc in _context.TiposCuotas on c.Id_TipoCuota equals tc.Id_TipoCuota
                    where c.Id_Entidad == idEntidad
                        && (c.Estado == "PENDIENTE" || c.Estado == "VENCIDA")
                        && (tc.Concepto == "SOCIO" || tc.Concepto == "SEPELIO")
                    select c
                ).ToListAsync();
            }

            // Carga los tipos de cuota: al estar trackeadas, EF completa la navegación TipoCuota.
            var idsTipo = cuotas.Select(c => c.Id_TipoCuota).Distinct().ToList();
            await _context.TiposCuotas.Where(t => idsTipo.Contains(t.Id_TipoCuota)).LoadAsync();

            return cuotas
                .OrderBy(c => c.Anio_Periodo).ThenBy(c => c.Mes_Periodo)
                .ThenBy(c => c.TipoCuota!.Concepto == "SOCIO" ? 0 : 1)
                .ToList();
        }

        public async Task<List<Cuota>> ObtenerLoteNichoAsync(int idEntidad, DateTime fechaHoraGeneracion)
        {
            // Trackeado: el caso de uso pasa todas estas cuotas a ANULADA en una transacción.
            return await (
                from c in _context.Cuotas
                join tc in _context.TiposCuotas on c.Id_TipoCuota equals tc.Id_TipoCuota
                where c.Id_Entidad == idEntidad
                    && tc.Concepto == "NICHO"
                    && c.FechaHoraGeneracion == fechaHoraGeneracion
                select c
            ).ToListAsync();
        }
    }
}
