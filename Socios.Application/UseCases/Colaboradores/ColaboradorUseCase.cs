using Socios.Application.DTOs;
using Socios.Application.Exceptions;
using Socios.Application.Interfaces;
using Socios.Application.UseCases.Prestaciones;
using Socios.Domain.Entities;
using System.Text.RegularExpressions;

namespace Socios.Application.UseCases.Colaboradores
{
    public class ColaboradorUseCase : IColaboradorUseCase
    {
        private readonly IColaboradorRepository _colaboradores;
        private readonly IContactoRepository _contactos;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEntidadRepository _entidades;
        private readonly IEntidadTipoRepository _entidadesTipo;
        private readonly IPrestacionRepository _prestaciones;
        public ColaboradorUseCase(
            IEntidadRepository entidades,
            IColaboradorRepository colaboradores,
            IContactoRepository contactos,
            IEntidadTipoRepository entidadesTipo,
            IPrestacionRepository prestaciones,
            IUnitOfWork unitOfWork)
        {
            _entidades = entidades;
            _colaboradores = colaboradores;
            _contactos = contactos;
            _entidadesTipo = entidadesTipo;
            _prestaciones = prestaciones;
            _unitOfWork = unitOfWork;
        }

        private const int IdTipoColaborador = 3;

        public async Task<List<ColaboradorDto>> BuscarAsync(string? busqueda)
        {
            var colaboradores = await _colaboradores.BuscarAsync(busqueda);

            return colaboradores.Select(col =>
            {
                var e = col.Entidad!;
                return new ColaboradorDto
                {
                    Id_Entidad = e.Id_Entidad,
                    Dni = e.Dni,
                    CuitCuil = e.CuitCuil,
                    Nombre = e.Nombre,
                    Apellido = e.Apellido,
                    RazonSocial = e.RazonSocial,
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
                        .ToList(),
                    IdPrestacion = col.Id_Prestacion,
                    ServicioPrestado = col.Prestacion?.NombrePrestacion
                };
            }).ToList();
        }
        /// <summary>
        /// Baja de colaborador por Id de entidad (el mismo que usan la modificación y la
        /// reactivación): pasa a INACTIVO y registra la baja con la fecha de hoy y el motivo.
        ///   - La entidad no es colaborador → 404 (RecursoNoEncontradoException).
        ///   - Ya estaba dado de baja        → 409 (ReglaNegocioException).
        /// </summary>
        public async Task BajaAsync(ColaboradorBajaDto dto)
        {
            var entidadTipo = await _entidadesTipo.ObtenerPorEntidadYTipoAsync(dto.IdEntidad!.Value, IdTipoColaborador)
                ?? throw new RecursoNoEncontradoException("No se encontró un colaborador para la entidad indicada.");

            if (entidadTipo.Estado == "INACTIVO")
                throw new ReglaNegocioException("El colaborador ya está dado de baja.");

            entidadTipo.Estado = "INACTIVO";
            await _colaboradores.RegistrarBajaAsync(new EntidadBaja
            {
                Id_EntidadTipo = entidadTipo.Id_EntidadTipo,
                Fecha_Baja = DateTime.Today,
                Motivo = dto.Motivo.Trim()
            });

            await _unitOfWork.GuardarCambiosAsync();
        }

        /// <summary>
        /// Alta de colaborador. Reglas:
        ///   - El documento puede ser DNI (7-8 dígitos) o CUIT/CUIL (11 dígitos).
        ///   - Si la entidad NO existe → la crea.
        ///   - Si YA existe y todavía NO es colaborador → la reutiliza (no la duplica).
        ///   - Si YA existe y YA es proveedor → corta con un error de negocio.
        /// Al final crea el Colaborador, su tipo "Colaborador" (ACTIVO) y los contactos, y
        /// confirma TODO junto en una única transacción.
        /// </summary>
        public async Task<int> CrearAsync(ColaboradorCrearDto dto)
        {
            var tipoDocumento = dto.TipoDocumento.Trim().ToUpperInvariant();
            var documento = dto.Documento.Trim();

            // Validación de largo según el tipo de documento (regla de negocio).
            if (tipoDocumento == "DNI" && !Regex.IsMatch(documento, @"^\d{7,8}$"))
                throw new ReglaNegocioException("El DNI debe tener 7 u 8 dígitos.");

            if (tipoDocumento == "CUIT" && !Regex.IsMatch(documento, @"^\d{11}$"))
                throw new ReglaNegocioException("El CUIT/CUIL debe tener 11 dígitos.");

            // El servicio prestado (prestación) tiene que existir, estar activa y ser del tipo que corresponde.
            await PrestacionAsignacion.ValidarAsync(_prestaciones, dto.IdPrestacion!.Value, Prestacion.TipoColaboracion);

            // ¿Ya existe una entidad con ese documento? Se busca por DNI o por CUIT según el tipo.
            var entidad = tipoDocumento == "DNI"
                ? await _entidades.ObtenerPorDniAsync(documento)
                : await _entidades.ObtenerPorCuitCuilAsync(documento);

            if (entidad is null)
            {
                // No existe → la creamos a partir de los datos del formulario.
                entidad = new Entidad
                {
                    Tipo = tipoDocumento,
                    Dni = tipoDocumento == "DNI" ? documento : null,
                    CuitCuil = tipoDocumento == "CUIT" ? documento : null,
                    Nombre = dto.Nombre.Trim().ToUpperInvariant(),
                    Apellido = dto.Apellido.Trim().ToUpperInvariant(),
                    RazonSocial = dto.RazonSocial?.Trim().ToUpperInvariant(),
                    Nacimiento = dto.FechaNacimiento,
                    Id_Ciudad = dto.IdCiudad!.Value,
                    Calle = dto.Calle.Trim().ToUpperInvariant(),
                    Altura = dto.Altura,
                    Observacion = dto.Observaciones?.Trim().ToUpperInvariant()
                };

                _entidades.Agregar(entidad);
            }
            else if (await _colaboradores.EsColaboradorAsync(entidad.Id_Entidad))
            {
                // Existe y ya es colaborador → no se puede dar de alta dos veces.
                throw new ReglaNegocioException("Ya existe un colaborador registrado con ese documento.");
            }

            // Colgamos de esa entidad el colaborador, su tipo (ACTIVO) y los contactos.
            // Al compartir la misma instancia de 'entidad', EF resuelve solo las claves foráneas.
            var colaborador = new Colaborador
            {
                Entidad = entidad,
                Id_Prestacion = dto.IdPrestacion!.Value
            };

            _colaboradores.Agregar(colaborador);

            _entidadesTipo.Agregar(new EntidadTipo
            {
                Entidad = entidad,
                Id_Tipo = IdTipoColaborador,
                Fecha_Alta = DateTime.Today,
                Estado = "ACTIVO"
            });

            AgregarContactos(entidad, dto.Telefonos, dto.Emails);

            // Recién acá se confirma TODO junto (una sola transacción: todo o nada).
            await _unitOfWork.GuardarCambiosAsync();

            // El id se completa después de guardar.
            return colaborador.Id_Colaborador;
        }

        /// <summary>Agrega los teléfonos y (si hay) los emails como contactos de la entidad.</summary>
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

        /// <summary>
        /// Modificar un colaborador. Solo se tocan razón social, fecha de nacimiento, servicio
        /// prestado, domicilio y contactos: la identidad (tipo de documento y documento) NO se
        /// modifica acá.
        ///
        /// Los contactos se reemplazan por completo: se borran los actuales y se cargan los
        /// que vienen en el dto. Todo se confirma en una única transacción.
        /// </summary>
        public async Task ModificarAsync(ColaboradorModificarDto dto)
        {
            // Ubicar el colaborador junto con su entidad (ambos trackeados para poder modificarlos).
            var colaborador = await _colaboradores.ObtenerConEntidadPorEntidadAsync(dto.IdEntidad)
                ?? throw new RecursoNoEncontradoException("No se encontró un colaborador para la entidad indicada.");

            var entidad = colaborador.Entidad
                ?? throw new InvalidOperationException("El colaborador no tiene una entidad asociada.");

            // El servicio prestado (prestación) tiene que existir, estar activa y ser del tipo que corresponde, salvo que se
            // mantenga la que ya tenía (aunque se haya dado de baja después).
            await PrestacionAsignacion.ValidarAsync(_prestaciones, dto.IdPrestacion!.Value, Prestacion.TipoColaboracion, colaborador.Id_Prestacion);

            // Datos de la entidad (empresa/persona) y domicilio.
            entidad.Nombre = dto.Nombre.Trim().ToUpperInvariant();
            entidad.Apellido = dto.Apellido.Trim().ToUpperInvariant();
            entidad.RazonSocial = dto.RazonSocial?.Trim().ToUpperInvariant();
            entidad.Nacimiento = dto.FechaNacimiento;
            entidad.Id_Ciudad = dto.IdCiudad!.Value;
            entidad.Calle = dto.Calle.Trim().ToUpperInvariant();
            entidad.Altura = dto.Altura;
            entidad.Observacion = dto.Observaciones?.Trim().ToUpperInvariant();

            // Servicio prestado.
            colaborador.Id_Prestacion = dto.IdPrestacion!.Value;

            // Reemplazar los contactos: se eliminan los actuales y se cargan los nuevos.
            var contactosActuales = await _contactos.ObtenerPorEntidadAsync(entidad.Id_Entidad);
            foreach (var contacto in contactosActuales)
                _contactos.Eliminar(contacto);

            AgregarContactos(entidad, dto.Telefonos, dto.Emails);

            // Confirmar todo junto (una sola transacción: todo o nada).
            await _unitOfWork.GuardarCambiosAsync();
        }

        /// <summary>
        /// Reactivación de colaborador. Recibe el Id de la entidad, que debe existir y estar
        /// INACTIVA como colaborador. Solo cambia el estado a ACTIVO.
        /// </summary>
        public async Task ReactivarAsync(ColaboradorReactivarDto dto)
        {
            // Ubicar la fila de tipo "Colaborador" de esa entidad (viene trackeada).
            var entidadTipo = await _entidadesTipo.ObtenerPorEntidadYTipoAsync(dto.IdEntidad, IdTipoColaborador)
                ?? throw new RecursoNoEncontradoException("No se encontró un colaborador para la entidad indicada.");

            // Regla de negocio: no se puede reactivar algo que ya está activo.
            if (entidadTipo.Estado == "ACTIVO")
                throw new ReglaNegocioException("El colaborador ya está activo.");

            entidadTipo.Estado = "ACTIVO";

            await _unitOfWork.GuardarCambiosAsync();
        }
    }
}