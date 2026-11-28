namespace Socios.Application.UseCases.Cuotas
{
    /// <summary>
    /// Reglas de edad y tramo de la cuota de sepelio. Es el ÚNICO lugar donde viven: las usan la
    /// generación de cuotas (CuotaUseCase) y la simulación del impacto de un cambio de tope o de
    /// importe (ConfiguracionCuotaUseCase), para que la simulación muestre exactamente lo que
    /// después hace la generación.
    /// </summary>
    public static class TramoSepelio
    {
        /// <summary>Edad en años cumplidos a la fecha indicada.</summary>
        public static int CalcularEdad(DateTime nacimiento, DateTime referencia)
        {
            var edad = referencia.Year - nacimiento.Year;
            if (nacimiento.Date > referencia.AddYears(-edad)) edad--;
            return edad;
        }

        /// <summary>
        /// Indica si corresponde el tramo "hasta el tope". El tope es inclusivo: con la edad igual
        /// al tope todavía corresponde "hasta"; recién por encima pasa a "más de".
        /// </summary>
        public static bool CorrespondeHasta(int edad, int edadTope) => edad <= edadTope;
    }
}
