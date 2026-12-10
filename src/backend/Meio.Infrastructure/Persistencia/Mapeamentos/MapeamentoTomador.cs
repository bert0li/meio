using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoTomador : IEntityTypeConfiguration<Tomador>
{
    public void Configure(EntityTypeBuilder<Tomador> entidade)
    {
        entidade.MapearTabelaDaEmpresa("tomadores");
        entidade.Property(item => item.Cnpj).HasMaxLength(14);
        entidade.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        entidade.HasIndex(item => new { item.EmpresaId, item.Cnpj }).IsUnique();
    }
}
