using Socios.Domain.Entities;

namespace Socios.Application.Interfaces
{
    public interface ISocioReingresoRepository
    {
        /// <summary>Indica si la entidad ya tuvo un reingreso (solo se permite uno).</summary>
        Task<bool> ExisteAsync(int idEntidad);

        /// <summary>Marca el reingreso para ser insertado. NO guarda: eso lo hace la unidad de trabajo.</summary>
        void Agregar(SocioReingreso reingreso);
    }
}
