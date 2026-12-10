using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoTomador : IEntityTypeConfiguration<Tomador>
{
    public void Configure(EntityTypeBuilder<Tomador> entidade)
    {
        entidade.MapearTabelaDaEmpresa("tomadores");
        entidade.Property(item => item.Email).HasMaxLength(254);
        entidade.Property(item => item.Telefone).HasMaxLength(20);
        entidade.Property(item => item.Endereco).HasMaxLength(500);
        entidade.Property(item => item.Observacao).HasMaxLength(1000);
        entidade.Property(item => item.Cnpj).HasMaxLength(14);
        entidade.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        entidade.HasIndex(item => new { item.EmpresaId, item.Cnpj }).IsUnique();
    }
}
