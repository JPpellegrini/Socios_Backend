namespace Socios.Domain.Entities
{
    public class Prestacion
    {
        /// <summary>Lo que aporta un colaborador al Centro (ingreso de caja: COLABORACIÓN).</summary>
        public const string TipoColaboracion = "COLABORACION";

        /// <summary>Lo que el Centro le paga a un proveedor (egreso de caja: PAGO A PROVEEDOR).</summary>
        public const string TipoServicio = "SERVICIO";

        public const string EstadoActiva = "ACTIVA";
        public const string EstadoInactiva = "INACTIVA";

        public int Id_Prestacion { get; set; }
        public string NombrePrestacion { get; set; } = null!;

        /// <summary>
        /// COLABORACION (solo se asigna a colaboradores) o SERVICIO (solo a proveedores). No se
        /// puede cambiar mientras la prestación esté en uso.
        /// </summary>
        public string Tipo { get; set; } = null!;

        /// <summary>
        /// ACTIVA o INACTIVA. Una prestación INACTIVA no se ofrece para asignar a proveedores ni
        /// colaboradores nuevos, pero los que ya la tienen la conservan (y sus movimientos también).
        /// </summary>
        public string Estado { get; set; } = EstadoActiva;
    }
}
