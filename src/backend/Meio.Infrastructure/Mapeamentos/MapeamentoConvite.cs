using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoConvite : IEntityTypeConfiguration<Convite>
{
    public void Configure(EntityTypeBuilder<Convite> entidade)
    {
        entidade.MapearTabelaDaEmpresa("convites");

        entidade.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(item => item.EmitidoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
