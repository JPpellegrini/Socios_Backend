using Socios.Application.DTOs;

namespace Socios.Application.UseCases.Usuarios
{
    public interface IUsuarioUseCase
    {
        Task<UsuarioDto> CrearAsync(UsuarioCrearDto dto);
        Task<UsuarioDto> DarDeBajaAsync(int idUsuario);
        Task<UsuarioDto> ModificarAsync(int idUsuario, UsuarioModificarDto dto);
    }
}
