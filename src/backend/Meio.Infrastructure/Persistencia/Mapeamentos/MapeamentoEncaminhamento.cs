using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoEncaminhamento : IEntityTypeConfiguration<Encaminhamento>
{
    public void Configure(EntityTypeBuilder<Encaminhamento> entidade)
    {
        entidade.MapearTabela("encaminhamentos", item => item.Id);

        entidade.HasOne<Empresa>()
            .WithMany()
            .HasForeignKey(item => item.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(item => item.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<Triagem>()
            .WithMany()
            .HasForeignKey(item => item.TriagemId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.Property(item => item.Motivo).HasMaxLength(1000);
    }
}
