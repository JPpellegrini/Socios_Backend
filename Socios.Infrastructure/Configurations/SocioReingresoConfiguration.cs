using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Socios.Domain.Entities;

namespace Socios.Infrastructure.Configurations
{
    public class SocioReingresoConfiguration : IEntityTypeConfiguration<SocioReingreso>
    {
        public void Configure(EntityTypeBuilder<SocioReingreso> builder)
        {
            builder.ToTable("socio_reingresos");
            builder.HasKey(r => r.Id_Reingreso);

            builder.Property(r => r.Fecha_Reingreso).IsRequired().HasColumnType("date");
            builder.Property(r => r.Modalidad).IsRequired().HasMaxLength(20);

            // Restrict: el historial de reingresos no se borra en cascada.
            builder.HasOne(r => r.Entidad)
                .WithMany()
                .HasForeignKey(r => r.Id_Entidad)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(r => r.Baja)
                .WithMany()
                .HasForeignKey(r => r.Id_Baja)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(r => r.Usuario)
                .WithMany()
                .HasForeignKey(r => r.Id_Usuario)
                .OnDelete(DeleteBehavior.Restrict);

            // Regla de negocio: un socio dado de baja por morosidad solo puede reingresar una vez.
            // El índice único lo garantiza también ante dos reingresos simultáneos.
            builder.HasIndex(r => r.Id_Entidad).IsUnique();
        }
    }
}
