using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoEmpresa : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> entidade)
    {
        entidade.MapearTabela("empresas", item => item.Id);
        entidade.Property(item => item.Cnpj).HasMaxLength(14);
        entidade.HasIndex(item => item.Cnpj).IsUnique();
    }
}
