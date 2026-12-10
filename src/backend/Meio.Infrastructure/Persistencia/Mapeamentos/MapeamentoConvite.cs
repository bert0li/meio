using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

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
