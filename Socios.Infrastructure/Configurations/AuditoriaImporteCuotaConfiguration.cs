using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Socios.Domain.Entities;

namespace Socios.Infrastructure.Configurations
{
    public class AuditoriaImporteCuotaConfiguration : IEntityTypeConfiguration<AuditoriaImporteCuota>
    {
        public void Configure(EntityTypeBuilder<AuditoriaImporteCuota> builder)
        {
            builder.ToTable("auditoria_importe_cuota");
            builder.HasKey(a => a.Id_Auditoria);

            // Restrict: un registro de auditoría no puede quedar huérfano ni borrarse en cascada.
            builder.HasOne(a => a.TipoCuota)
                .WithMany()
                .HasForeignKey(a => a.Id_TipoCuota)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(a => a.Usuario)
                .WithMany()
                .HasForeignKey(a => a.Id_Usuario)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(a => a.FechaHora).IsRequired();
            // Mismo tipo que tipo_cuotas.Importe.
            builder.Property(a => a.ImporteAnterior).IsRequired().HasColumnType("decimal(18,2)");
            builder.Property(a => a.ImporteNuevo).IsRequired().HasColumnType("decimal(18,2)");

            // Las consultas se filtran por tipo de cuota y se ordenan por fecha.
            builder.HasIndex(a => new { a.Id_TipoCuota, a.FechaHora });
        }
    }
}
