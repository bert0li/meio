using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoUsuario : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> entidade)
    {
        entidade.MapearTabela("usuarios", item => item.Id);
        entidade.Property(item => item.Email).HasMaxLength(254);
        entidade.HasIndex(item => item.Email).IsUnique();
        // Mantém a coluna histórica disponível para reversão da versão anterior.
        entidade.Property<string>("SenhaProtegida").HasMaxLength(512);

        entidade.Property(item => item.EmissorIdentidade).UseCollation("utf8mb4_bin");
        entidade.Property(item => item.SujeitoIdentidade).UseCollation("utf8mb4_bin");
        entidade.HasIndex(item => new { item.EmissorIdentidade, item.SujeitoIdentidade }).IsUnique();
    }
}
