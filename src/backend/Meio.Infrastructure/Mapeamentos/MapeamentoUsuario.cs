using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoUsuario : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> entidade)
    {
        entidade.MapearTabela("usuarios", item => item.Id);
        entidade.Property(item => item.Email).HasMaxLength(254);
        entidade.HasIndex(item => item.Email).IsUnique();
        entidade.Property(item => item.EhAdm).HasColumnName("ehAdm").HasColumnType("bit(1)").HasDefaultValue(false);
        entidade.HasIndex(item => new { item.OperadorMei, item.EhAdm });
        // Mantém a coluna histórica disponível para reversão da versão anterior.
        entidade.Property<string>("SenhaProtegida").HasMaxLength(512);

        entidade.Property(item => item.EmissorIdentidade).UseCollation("utf8mb4_bin");
        entidade.Property(item => item.SujeitoIdentidade).UseCollation("utf8mb4_bin");
        entidade.HasIndex(item => new { item.EmissorIdentidade, item.SujeitoIdentidade }).IsUnique();
    }
}
