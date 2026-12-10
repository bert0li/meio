using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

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
