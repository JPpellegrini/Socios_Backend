using Socios.Application.DTOs;

namespace Socios.Application.UseCases.Socios
{
    /// <summary>
    /// Punto de entrada de los casos de uso del socio (alta, visualización, etc.).
    ///
    /// Define QUÉ operaciones existen, sin atarse a CÓMO se resuelven por dentro.
    /// El controlador depende de esta interfaz, no de la implementación concreta
    /// (principio de inversión de dependencias: dependemos de abstracciones).
    /// </summary>
    public interface ISocioUseCase
    {
        /// <summary>Da de alta un socio y devuelve el Id generado.</summary>
        Task<int> CrearAsync(SocioCrearDto dto);

        /// <summary>
        /// Trae todos los datos de un socio para visualizarlo / editarlo.
        /// Devuelve null si no existe.
        /// </summary>
        Task<SocioDetalleDto?> VisualizarAsync(int idSocio);
        Task BajaAsync(SocioBajaDto dto);

        /// <summary>Modifica los datos editables de un socio (domicilio, datos de socio y contactos).</summary>
        Task ModificarAsync(SocioModificarDto dto);

        /// <summary>Vista previa de la baja por morosidad: socios que hoy serían dados de baja.</summary>
        Task<SociosMorososDto> ListarMorososAsync();

        /// <summary>Da de baja por morosidad (MORA) a los socios que hoy cumplen la condición.</summary>
        Task<BajaMorosidadResultadoDto> DarDeBajaMorososAsync();
    }
}
