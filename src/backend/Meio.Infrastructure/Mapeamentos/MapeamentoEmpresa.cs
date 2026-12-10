using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoEmpresa : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> entidade)
    {
        entidade.MapearTabela("empresas", item => item.Id);
        entidade.Property(item => item.Cnpj).HasMaxLength(14);
        entidade.HasIndex(item => item.Cnpj).IsUnique();
    }
}
