using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Socios.Domain.Entities;

namespace Socios.Infrastructure.Configurations
{
    public class AuditoriaEdadTopeConfiguration : IEntityTypeConfiguration<AuditoriaEdadTope>
    {
        public void Configure(EntityTypeBuilder<AuditoriaEdadTope> builder)
        {
            builder.ToTable("auditoria_edad_tope");
            builder.HasKey(a => a.Id_Auditoria);

            // Restrict: un registro de auditoría no puede quedar huérfano ni borrarse en cascada.
            builder.HasOne(a => a.TipoPlan)
                .WithMany()
                .HasForeignKey(a => a.Id_TipoPlan)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(a => a.Usuario)
                .WithMany()
                .HasForeignKey(a => a.Id_Usuario)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(a => a.FechaHora).IsRequired();
            builder.Property(a => a.EdadTopeAnterior).IsRequired();
            builder.Property(a => a.EdadTopeNueva).IsRequired();

            // Las consultas se filtran por plan y se ordenan por fecha.
            builder.HasIndex(a => new { a.Id_TipoPlan, a.FechaHora });
        }
    }
}
