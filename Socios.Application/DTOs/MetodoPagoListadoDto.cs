namespace Socios.Application.DTOs
{
    /// <summary>
    /// Método de pago para los desplegables de cobro de cuotas y de movimientos de caja.
    /// Solo lectura: en esta etapa no hay alta, baja ni modificación de métodos de pago.
    /// </summary>
    public class MetodoPagoListadoDto
    {
        public int IdMetodoPago { get; set; }
        public string Nombre { get; set; } = null!;
    }
}
