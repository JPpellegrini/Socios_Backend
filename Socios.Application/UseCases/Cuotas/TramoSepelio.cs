using Socios.Domain.Entities;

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

        /// <summary>
        /// Resuelve el tipo de cuota de sepelio que le corresponde a un socio, según su plan
        /// y su edad actual: tramo "hasta el tope" si edad &lt;= tope, "más de" si la supera.
        /// Es una función pura (no consulta la base): recibe todos los planes de sepelio ya
        /// cargados, así sirve igual para un socio que para miles. Si el dato del socio no
        /// alcanza para decidir, devuelve null y el motivo; quien llama decide si corta
        /// (individual) o lo informa y sigue (masiva).
        /// </summary>
        public static TipoCuota? Resolver(
            string? planSocio, DateTime? nacimiento, IReadOnlyCollection<TipoPlan> planesSepelio,
            DateTime hoy, out string? motivo)
        {
            var plan = planSocio?.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(plan))
            {
                motivo = "Tiene sepelio pero no tiene un plan asignado.";
                return null;
            }

            if (nacimiento is null)
            {
                motivo = "Tiene sepelio pero no tiene fecha de nacimiento.";
                return null;
            }

            // El tramo "hasta" lleva el tope de edad; el tramo "más de" lo tiene en null.
            var delPlan = planesSepelio.Where(p => p.Tipo_Plan == plan).ToList();
            var tramoHasta = delPlan.FirstOrDefault(p => p.EdadTope.HasValue);
            var tramoMasDe = delPlan.FirstOrDefault(p => !p.EdadTope.HasValue);
            if (tramoHasta is null || tramoMasDe is null)
            {
                motivo = $"El plan '{plan}' no tiene la configuración de sepelio completa (tramos hasta/más de).";
                return null;
            }

            var edad = CalcularEdad(nacimiento.Value, hoy);

            // "hasta el tope" incluye la edad igual al tope; recién por encima pasa a "más de".
            motivo = null;
            return CorrespondeHasta(edad, tramoHasta.EdadTope!.Value) ? tramoHasta.TipoCuota : tramoMasDe.TipoCuota;
        }
    }
}
