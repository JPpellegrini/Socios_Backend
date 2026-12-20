using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Domain.Entities;

namespace Socios.Application.UseCases.Empleados
{
    public class EmpleadoUseCase : IEmpleadoUseCase
    {
        private readonly IEmpleadoRepository _empleados;
        private readonly IContactoRepository _contactos;
        private readonly IEntidadRepository _entidades;
        private readonly ICiudadRepository _ciudades;
        private readonly IUnitOfWork _unitOfWork;

        public EmpleadoUseCase(
            IEmpleadoRepository empleados,
            IContactoRepository contactos,
            IEntidadRepository entidades,
            ICiudadRepository ciudades,
            IUnitOfWork unitOfWork)
        {
            _empleados = empleados;
            _contactos = contactos;
            _entidades = entidades;
            _ciudades = ciudades;
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Alta de empleado
        /// </summary>
        public async Task<int> CrearAsync(EmpleadoCrearDto dto)
        {
            var dni = dto.Dni.Trim();

            // 1) ¿Ya existe la entidad?
            var entidad = await _empleados.ObtenerPorDniAsync(dni);

            if (entidad is null)
            {
                entidad = new Entidad
                {
                    Tipo = "DNI",
                    Dni = dni,
                    Nombre = dto.Nombre.Trim(),
                    Apellido = dto.Apellido.Trim(),
                    Nacimiento = dto.Nacimiento,
                    Sexo = dto.Sexo,
                    Id_Ciudad = dto.IdCiudad!.Value,
                    Calle = dto.Calle.Trim(),
                    Altura = dto.Altura,
                    Observacion = dto.Observaciones?.Trim()
                };

                _empleados.AgregarEntidad(entidad);
            }

            // 2) Verificar si ya es empleado
            if (await _empleados.EsEmpleadoAsync(entidad.Id_Entidad))
                throw new ReglaNegocioException("Ya existe un empleado registrado con ese DNI.");

            // 3) Colgar tipo "Empleado"
            _empleados.AgregarEntidadTipo(new EntidadTipo
            {
                Entidad = entidad,
                Id_Tipo = 4,
                Fecha_Alta = DateTime.Today,
                Estado = "ACTIVO"
            });

            // 4) Agregar contactos
            AgregarContactos(entidad, dto.Telefonos, dto.Emails);

            // 5) Confirmar todo junto
            await _unitOfWork.GuardarCambiosAsync();

            return entidad.Id_Entidad;
        }

        /// <summary>
        /// Detalle de un empleado (activo o dado de baja). Devuelve null si la entidad no existe
        /// o nunca fue empleado.
        /// </summary>
        public async Task<EmpleadoDto?> VisualizarAsync(int idEntidad)
        {
            // Una entidad puede tener más de un registro de tipo "Empleado": vale el último.
            var entidadTipo = await _empleados.ObtenerUltimoEntidadTipoAsync(idEntidad);
            if (entidadTipo is null)
                return null;

            var entidad = await _empleados.ObtenerPorIdAsync(idEntidad);
            if (entidad is null)
                return null;

            var contactos = await _contactos.ObtenerPorEntidadAsync(idEntidad);

            return new EmpleadoDto
            {
                Id_Entidad = entidad.Id_Entidad,
                Dni = entidad.Dni,
                CuitCuil = entidad.CuitCuil,
                Nombre = entidad.Nombre,
                Apellido = entidad.Apellido,
                Sexo = entidad.Sexo,
                Nacimiento = entidad.Nacimiento,
                Calle = entidad.Calle,
                Altura = entidad.Altura,
                Observacion = entidad.Observacion,
                Ciudad = entidad.Ciudad,
                Telefonos = contactos.Where(c => c.Tipo == "TELEFONO").Select(c => c.ContactoEntidad).ToList(),
                Emails = contactos.Where(c => c.Tipo == "MAIL").Select(c => c.ContactoEntidad).ToList(),
                Estado = entidadTipo.Estado,
                FechaAlta = entidadTipo.Fecha_Alta
            };
        }

        /// <summary>
        /// Baja de empleado por Id de entidad (el mismo que usan la modificación y la
        /// reactivación): pasa a INACTIVO y registra la baja con la fecha de hoy y el motivo.
        ///   - La entidad no es empleado → 404 (RecursoNoEncontradoException).
        ///   - Ya estaba dado de baja    → 409 (ReglaNegocioException).
        /// </summary>
        public async Task BajaAsync(EmpleadoBajaDto dto)
        {
            // Una entidad puede tener más de un registro de tipo "Empleado": vale el último.
            var entidadTipo = await _empleados.ObtenerUltimoEntidadTipoAsync(dto.IdEntidad!.Value)
                ?? throw new RecursoNoEncontradoException("No se encontró un empleado para la entidad indicada.");

            if (entidadTipo.Estado == "INACTIVO")
                throw new ReglaNegocioException("El empleado ya está dado de baja.");

            entidadTipo.Estado = "INACTIVO";
            await _empleados.RegistrarBajaAsync(new EntidadBaja
            {
                Id_EntidadTipo = entidadTipo.Id_EntidadTipo,
                Fecha_Baja = DateTime.Today,
                Motivo = dto.Motivo.Trim()
            });

            await _unitOfWork.GuardarCambiosAsync();
        }

        /// <summary>
        /// Modificar empleado.
        ///   - La entidad no existe o nunca fue empleado → 404.
        ///   - La ciudad indicada no existe              → 404.
        ///   - DNI o CUIT/CUIL de otra persona            → 409.
        /// </summary>
        public async Task ModificarAsync(EmpleadoModificarDto dto)
        {
            if (await _empleados.ObtenerUltimoEntidadTipoAsync(dto.IdEntidad) is null)
                throw new RecursoNoEncontradoException("No se encontró un empleado para la entidad indicada.");

            var entidad = await _empleados.ObtenerPorIdAsync(dto.IdEntidad)
                ?? throw new RecursoNoEncontradoException("No se encontró un empleado para la entidad indicada.");

            if (dto.IdCiudad.HasValue && await _ciudades.GetByIdAsync(dto.IdCiudad.Value) is null)
                throw new RecursoNoEncontradoException($"No existe la ciudad con el Id {dto.IdCiudad.Value}.");

            // DNI y CUIT/CUIL se pueden cambiar, pero no pueden pertenecer a otra persona.
            if (!string.IsNullOrWhiteSpace(dto.Dni))
            {
                var dni = dto.Dni.Trim();
                if (dni != entidad.Dni)
                {
                    var otra = await _entidades.ObtenerPorDniAsync(dni);
                    if (otra is not null && otra.Id_Entidad != entidad.Id_Entidad)
                        throw new ReglaNegocioException($"Ya existe otra persona registrada con el DNI {dni}.");
                }
                entidad.Dni = dni;
            }

            if (!string.IsNullOrWhiteSpace(dto.CuitCuil))
            {
                var cuit = dto.CuitCuil.Trim();
                if (cuit != entidad.CuitCuil)
                {
                    var otra = await _entidades.ObtenerPorCuitCuilAsync(cuit);
                    if (otra is not null && otra.Id_Entidad != entidad.Id_Entidad)
                        throw new ReglaNegocioException($"Ya existe otra persona registrada con el CUIT/CUIL {cuit}.");
                }
                entidad.CuitCuil = cuit;
            }

            if (!string.IsNullOrWhiteSpace(dto.Nombre))
                entidad.Nombre = dto.Nombre.Trim();

            if (!string.IsNullOrWhiteSpace(dto.Apellido))
                entidad.Apellido = dto.Apellido.Trim();

            if (!string.IsNullOrWhiteSpace(dto.Sexo))
                entidad.Sexo = dto.Sexo.Trim();

            if (dto.Nacimiento.HasValue)
                entidad.Nacimiento = dto.Nacimiento.Value;

            // Domicilio
            if (dto.IdCiudad.HasValue)
                entidad.Id_Ciudad = dto.IdCiudad.Value;

            if (!string.IsNullOrWhiteSpace(dto.Calle))
                entidad.Calle = dto.Calle.Trim();

            if (dto.Altura.HasValue)
                entidad.Altura = dto.Altura;

            if (!string.IsNullOrWhiteSpace(dto.Observaciones))
                entidad.Observacion = dto.Observaciones.Trim();

            // Contactos (reemplazo completo)
            var telefonosExistentes = entidad.Contactos
                .Where(c => c.Tipo == "TELEFONO")
                .ToList();
            foreach (var tel in telefonosExistentes)
                entidad.Contactos.Remove(tel);

            var mailsExistentes = entidad.Contactos
                .Where(c => c.Tipo == "MAIL")
                .ToList();
            foreach (var mail in mailsExistentes)
                entidad.Contactos.Remove(mail);

            _empleados.ActualizarEntidad(entidad);

            // Reemplazar contactos
            var contactosActuales = await _contactos.ObtenerPorEntidadAsync(entidad.Id_Entidad);
            foreach (var contacto in contactosActuales)
                _contactos.Eliminar(contacto);

            AgregarContactos(entidad, dto.Telefonos, dto.Emails);

            await _unitOfWork.GuardarCambiosAsync();
        }

        private void AgregarContactos(Entidad entidad, List<string> telefonos, List<string>? emails)
        {
            foreach (var telefono in telefonos)
            {
                _contactos.Agregar(new Contacto
                {
                    Entidad = entidad,
                    Tipo = "TELEFONO",
                    ContactoEntidad = telefono.Trim()
                });
            }

            if (emails is not null)
            {
                foreach (var email in emails)
                {
                    _contactos.Agregar(new Contacto
                    {
                        Entidad = entidad,
                        Tipo = "MAIL",
                        ContactoEntidad = email.Trim()
                    });
                }
            }
        }

        public async Task<List<EmpleadoDto>> BuscarAsync(string? busqueda)
        {
            var empleados = await _empleados.BuscarAsync(busqueda);

            return empleados.Select(e => new EmpleadoDto
            {
                Id_Entidad = e.Id_Entidad,
                Dni = e.Dni,
                CuitCuil = e.CuitCuil,
                Nombre = e.Nombre,
                Apellido = e.Apellido,
                Sexo = e.Sexo,
                Nacimiento = e.Nacimiento,
                Calle = e.Calle,
                Altura = e.Altura,
                Observacion = e.Observacion,
                Ciudad = e.Ciudad,
                Telefonos = e.Contactos
                    .Where(c => c.Tipo == "TELEFONO")
                    .Select(c => c.ContactoEntidad)
                    .ToList(),
                Emails = e.Contactos
                    .Where(c => c.Tipo == "MAIL")
                    .Select(c => c.ContactoEntidad)
                    .ToList()
            }).ToList();
        }
        /// <summary>
        /// Reactivación de empleado. Recibe el Id de la entidad, que debe existir y estar
        /// INACTIVA como empleado. Solo cambia el estado a ACTIVO.
        /// </summary>
        public async Task ReactivarAsync(EmpleadoReactivarDto dto)
        {
            // Regla de negocio: no se puede reactivar algo que ya está activo.
            // Se valida antes de buscar la fila porque una entidad puede tener más de un registro
            // de tipo "Empleado" (el alta crea uno nuevo si el anterior quedó INACTIVO).
            if (await _empleados.EsEmpleadoAsync(dto.IdEntidad))
                throw new ReglaNegocioException("El empleado ya está activo.");

            // Ubicar el último registro de tipo "Empleado" de esa entidad (viene trackeado).
            var entidadTipo = await _empleados.ObtenerUltimoEntidadTipoAsync(dto.IdEntidad)
                ?? throw new RecursoNoEncontradoException("No se encontró un empleado para la entidad indicada.");

            entidadTipo.Estado = "ACTIVO";

            await _unitOfWork.GuardarCambiosAsync();
        }

    }
}