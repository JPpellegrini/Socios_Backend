using Socios.Application.DTOs;

namespace Socios.Application.UseCases.Socios
{
    public interface ISocioReingresoUseCase
    {
        /// <summary>Simula el reingreso a la fecha de hoy, sin modificar nada.</summary>
        Task<SocioReingresoSimulacionDto> SimularAsync(int idSocio);

        /// <summary>Reingresa al socio dado de baja por morosidad (ver reglas en la implementación).</summary>
        Task<SocioReingresoResultadoDto> ReingresarAsync(SocioReingresoDto dto, int idUsuario);
    }
}
