using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoRegistroAuditoria : IEntityTypeConfiguration<RegistroAuditoria>
{
    public void Configure(EntityTypeBuilder<RegistroAuditoria> entidade)
    {
        entidade.MapearTabela("registros_auditoria", item => item.Id);

        entidade.HasOne<Empresa>()
            .WithMany()
            .HasForeignKey(item => item.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(item => item.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.Property(item => item.Motivo).HasMaxLength(1000);
        entidade.HasIndex(item => new { item.EmpresaId, item.OcorridoEm });
    }
}
