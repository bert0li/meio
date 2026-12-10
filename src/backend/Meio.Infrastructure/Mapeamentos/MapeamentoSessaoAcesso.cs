using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoSessaoAcesso : IEntityTypeConfiguration<SessaoAcesso>
{
    public void Configure(EntityTypeBuilder<SessaoAcesso> entidade)
    {
        entidade.MapearTabela("sessoes_acesso", item => item.Id);

        entidade.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(item => item.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.Property(item => item.CredencialProtegida)
            .HasColumnType("longtext")
            .Metadata.SetMaxLength(null);
        entidade.HasIndex(item => new { item.UsuarioId, item.RevogadaEm });
    }
}
