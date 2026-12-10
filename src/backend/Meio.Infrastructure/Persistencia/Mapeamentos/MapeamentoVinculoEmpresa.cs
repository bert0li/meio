using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoVinculoEmpresa : IEntityTypeConfiguration<VinculoEmpresa>
{
    public void Configure(EntityTypeBuilder<VinculoEmpresa> entidade)
    {
        entidade.MapearTabelaDaEmpresa("vinculos_empresa");

        entidade.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(item => item.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => new { item.UsuarioId, item.EmpresaId }).IsUnique();
    }
}
