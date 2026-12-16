using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Entidades;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.Codeudores
{
    /// <summary>
    /// Casos de uso del codeudor.
    ///
    /// El codeudor es, por debajo, una ENTIDAD (persona) que avala a uno o más socios: el alta
    /// delega en el de entidad, y la relación con cada socio vive en la tabla codeudores.
    /// </summary>
    public class CodeudorUseCase : ICodeudorUseCase
    {
        private readonly IEntidadUseCase _entidadUseCase;
        private readonly IEntidadRepository _entidades;
        private readonly IContactoRepository _contactos;
        private readonly ICodeudorRepository _codeudores;
        private readonly ISocioRepository _socios;
        private readonly ICiudadRepository _ciudades;
        private readonly IUnitOfWork _unitOfWork;

        public CodeudorUseCase(
            IEntidadUseCase entidadUseCase,
            IEntidadRepository entidades,
            IContactoRepository contactos,
            ICodeudorRepository codeudores,
            ISocioRepository socios,
            ICiudadRepository ciudades,
            IUnitOfWork unitOfWork)
        {
            _entidadUseCase = entidadUseCase;
            _entidades = entidades;
            _contactos = contactos;
            _codeudores = codeudores;
            _socios = socios;
            _ciudades = ciudades;
            _unitOfWork = unitOfWork;
        }

        /// <summary>Da de alta la entidad del codeudor y devuelve su Id de entidad.</summary>
        public Task<int> CrearAsync(CodeudorCrearDto dto)
        {
            // CodeudorCrearDto hereda de EntidadCrearDto: se pasa tal cual al alta de entidad.
            return _entidadUseCase.CrearAsync(dto);
        }

        /// <summary>
        /// Datos del codeudor, con los socios que avala. Solo se consulta como codeudor una
        /// entidad que avale al menos a un socio → si no, 404.
        /// </summary>
        public async Task<CodeudorDetalleDto> ObtenerAsync(int idEntidad)
        {
            if (!await _codeudores.EsCodeudorAsync(idEntidad))
                throw new RecursoNoEncontradoException($"No se encontró un codeudor con el Id de entidad {idEntidad}.");

            return await _codeudores.ObtenerDetalleAsync(idEntidad)
                ?? throw new RecursoNoEncontradoException($"No se encontró un codeudor con el Id de entidad {idEntidad}.");
        }

        /// <summary>
        /// Modifica los datos personales del codeudor. Reglas:
        ///   - Tiene que avalar al menos a un socio → si no, 404.
        ///   - La ciudad tiene que existir → si no, 404.
        ///   - El DNI se puede corregir, pero no puede ser el de otra persona → 409.
        ///   - Teléfonos y correos reemplazan a los actuales.
        /// La persona es una sola: si además es socio (u otro tipo de entidad), el cambio se ve
        /// también ahí. Todo se confirma junto, en una única transacción.
        /// </summary>
        public async Task ModificarAsync(CodeudorModificarDto dto)
        {
            var idEntidad = dto.IdEntidad!.Value;

            if (!await _codeudores.EsCodeudorAsync(idEntidad))
                throw new RecursoNoEncontradoException($"No se encontró un codeudor con el Id de entidad {idEntidad}.");

            var entidad = await _entidades.GetByIdAsync(idEntidad)
                ?? throw new RecursoNoEncontradoException($"No se encontró un codeudor con el Id de entidad {idEntidad}.");

            if (await _ciudades.GetByIdAsync(dto.IdCiudad!.Value) is null)
                throw new RecursoNoEncontradoException($"No existe la ciudad con el Id {dto.IdCiudad.Value}.");

            var dni = dto.Dni.Trim();
            if (dni != entidad.Dni)
            {
                var otra = await _entidades.ObtenerPorDniAsync(dni);
                if (otra is not null && otra.Id_Entidad != idEntidad)
                    throw new ReglaNegocioException($"Ya existe otra persona registrada con el DNI {dni}.");
            }

            // Mismo criterio que el alta: los textos se guardan sin espacios al principio ni al final.
            entidad.Dni = dni;
            entidad.Nombre = dto.Nombre.Trim();
            entidad.Apellido = dto.Apellido.Trim();
            entidad.Sexo = dto.Sexo?.Trim();
            entidad.Nacimiento = dto.FechaNacimiento;
            entidad.Id_Ciudad = dto.IdCiudad.Value;
            entidad.Calle = dto.Calle.Trim();
            entidad.Altura = dto.Altura;
            entidad.Observacion = dto.Observaciones?.Trim();

            // Reemplazar los contactos: se eliminan los actuales y se cargan los nuevos.
            foreach (var contacto in await _contactos.ObtenerPorEntidadAsync(idEntidad))
                _contactos.Eliminar(contacto);

            foreach (var telefono in dto.Telefonos)
                _contactos.Agregar(new Contacto { Entidad = entidad, Tipo = "TELEFONO", ContactoEntidad = telefono.Trim() });

            foreach (var email in dto.Emails ?? new List<string>())
                _contactos.Agregar(new Contacto { Entidad = entidad, Tipo = "MAIL", ContactoEntidad = email.Trim() });

            await _unitOfWork.GuardarCambiosAsync();
        }

        /// <summary>Codeudores del socio (por Id de socio) → 404 si el socio no existe.</summary>
        public async Task<List<CodeudorAsignadoDto>> ListarDeSocioAsync(int idSocio)
        {
            var idEntidadSocio = await ObtenerIdEntidadSocioAsync(idSocio);
            return await _codeudores.ListarPorSocioAsync(idEntidadSocio);
        }

        /// <summary>
        /// Reemplaza los codeudores del socio por la lista recibida. Reglas:
        ///   - El socio tiene que existir → 404.
        ///   - Al menos un codeudor (misma regla que el alta del socio) → 409.
        ///   - Cada codeudor tiene que ser una entidad existente → 409 (como en el alta).
        ///   - El socio no puede ser su propio codeudor → 409.
        /// Los Id repetidos se toman una sola vez. Se quitan las relaciones que no están en la lista
        /// y se agregan las nuevas; las que se mantienen no se tocan. Devuelve la lista resultante.
        /// </summary>
        public async Task<List<CodeudorAsignadoDto>> ReemplazarDeSocioAsync(int idSocio, CodeudoresSocioModificarDto dto)
        {
            var idEntidadSocio = await ObtenerIdEntidadSocioAsync(idSocio);

            var nuevos = dto.Codeudores.Distinct().ToList();
            if (nuevos.Count == 0)
                throw new ReglaNegocioException("Debe asignar al menos un codeudor al socio.");

            if (nuevos.Contains(idEntidadSocio))
                throw new ReglaNegocioException("El socio no puede ser su propio codeudor.");

            foreach (var idEntidadCodeudor in nuevos)
                if (!await _entidades.ExisteAsync(idEntidadCodeudor))
                    throw new ReglaNegocioException($"No existe una entidad con el Id {idEntidadCodeudor} para asignar como codeudor.");

            var actuales = await _codeudores.ObtenerRelacionesPorSocioAsync(idEntidadSocio);

            foreach (var relacion in actuales.Where(r => !nuevos.Contains(r.Id_EntidadCodeudor)))
                _codeudores.Eliminar(relacion);

            var yaAsignados = actuales.Select(r => r.Id_EntidadCodeudor).ToHashSet();
            foreach (var idEntidadCodeudor in nuevos.Where(id => !yaAsignados.Contains(id)))
                _codeudores.Agregar(new Codeudor { Id_Entidad = idEntidadSocio, Id_EntidadCodeudor = idEntidadCodeudor });

            await _unitOfWork.GuardarCambiosAsync();

            return await _codeudores.ListarPorSocioAsync(idEntidadSocio);
        }

        private async Task<int> ObtenerIdEntidadSocioAsync(int idSocio) =>
            await _socios.ObtenerIdEntidadAsync(idSocio)
                ?? throw new RecursoNoEncontradoException($"No se encontró el socio con el Id {idSocio}.");
    }
}
