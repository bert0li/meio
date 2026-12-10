using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoServicoPrestado : IEntityTypeConfiguration<ServicoPrestado>
{
    public void Configure(EntityTypeBuilder<ServicoPrestado> entidade)
    {
        entidade.MapearTabelaDaEmpresa("servicos_prestados");
        entidade.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        entidade.Property(item => item.CodigoTributacaoNacional).HasMaxLength(6);
        entidade.Property(item => item.Descricao).HasMaxLength(1000);
        entidade.HasIndex(item => new { item.EmpresaId, item.Nome });
    }
}
