using Socios.Application.DTOs;
using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    public interface ICuotaRepository
    {
        /// <summary>
        /// Trae las cuotas para la grilla, cruzadas con el socio y el tipo de cuota.
        /// Filtros opcionales (combinados con AND): socio (Nombre/Apellido/DNI),
        /// tipo de cuota (concepto) y estado.
        /// </summary>
        Task<List<CuotaListadoDto>> BuscarAsync(CuotaFiltroDto filtro);

        /// <summary>
        /// Trae las claves (concepto + mes + año) de las cuotas vigentes (no anuladas) que ya
        /// tiene la entidad dentro del rango de períodos, para no generar duplicados. El rango
        /// se expresa como clave comparable año*100 + mes (ej. 202603).
        /// </summary>
        Task<List<CuotaClaveDto>> ObtenerClavesPeriodoAsync(int idEntidad, int desdeClave, int hastaClave);

        /// <summary>
        /// Trae las claves (entidad + concepto) de todas las cuotas vigentes (no anuladas) de
        /// un mes/año, de todos los socios, para no duplicar en la generación masiva.
        /// </summary>
        Task<List<CuotaClaveDto>> ObtenerClavesMesAsync(int mes, int anio);

        /// <summary>Marca la cuota para ser insertada. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(Cuota cuota);

        /// <summary>
        /// Trae la cuota por su Id (Id_Deuda), con su tipo de cuota incluido (para conocer
        /// el concepto) y trackeada para poder modificarla (anular). Null si no existe.
        /// </summary>
        Task<Cuota?> ObtenerPorIdAsync(int idDeuda);

        /// <summary>
        /// Trae el lote de cuotas de NICHO de una entidad generadas en el mismo instante
        /// (misma FechaHoraGeneracion), trackeadas, para anularlas en cascada. El instante
        /// compartido identifica las cuotas creadas en una misma asignación de nicho.
        /// </summary>
        Task<List<Cuota>> ObtenerLoteNichoAsync(int idEntidad, DateTime fechaHoraGeneracion);

        /// <summary>
        /// Trae los datos para imprimir el comprobante de cada cuota indicada: la cuota, el
        /// socio (nombre, domicilio, plan) y la ubicación de su nicho si tiene. Solo lectura.
        /// Las cuotas inexistentes simplemente no vienen en el resultado.
        /// </summary>
        Task<List<CuotaComprobanteDto>> ObtenerParaComprobanteAsync(IReadOnlyCollection<int> idsCuota);

        /// <summary>
        /// Trae la cuota a cobrar BLOQUEANDO su fila (SELECT ... FOR UPDATE) hasta que termine
        /// la transacción, trackeada para modificarla. Así dos cobros simultáneos de la misma
        /// cuota no pasan los dos: el segundo espera y ve la cuota ya pagada. Debe llamarse
        /// dentro de una transacción (IUnitOfWork.EjecutarEnTransaccionAsync). Null si no existe.
        /// </summary>
        Task<Cuota?> ObtenerParaPagoAsync(int idDeuda);

        /// <summary>
        /// Cuota adeudada (PENDIENTE o VENCIDA) del concepto indicado de la entidad en el mismo
        /// período, con su tipo de cuota cargado y trackeada. La usa el cobro para cobrar juntas la
        /// cuota de socio y la de sepelio de un mes. Con 'bloquear' la fila queda bloqueada (FOR
        /// UPDATE) hasta el final de la transacción en curso. Null si no hay.
        /// </summary>
        Task<Cuota?> ObtenerAdeudadaDelPeriodoAsync(int idEntidad, int mes, int anio, string concepto, bool bloquear);

        /// <summary>
        /// Cuotas adeudadas (PENDIENTE o VENCIDA) de los conceptos SOCIO y SEPELIO de la entidad,
        /// con su tipo de cuota cargado y trackeadas (el reingreso las cobra o las anula). Las de
        /// NICHO no se incluyen: su financiación sigue su propio curso. Con 'bloquear' las filas
        /// quedan bloqueadas (FOR UPDATE) hasta el final de la transacción en curso, que tiene que
        /// existir (IUnitOfWork.EjecutarEnTransaccionAsync). Ordenadas por período y concepto.
        /// </summary>
        Task<List<Cuota>> ObtenerAdeudadasSocioSepelioAsync(int idEntidad, bool bloquear);
    }
}
