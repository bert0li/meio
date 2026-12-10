using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoServicoPrestado : IEntityTypeConfiguration<ServicoPrestado>
{
    public void Configure(EntityTypeBuilder<ServicoPrestado> entidade)
    {
        entidade.MapearTabelaDaEmpresa("servicos_prestados");
        entidade.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        entidade.Property(item => item.CodigoTributacaoNacional).HasMaxLength(6);
        entidade.HasIndex(item => new { item.EmpresaId, item.Nome });
    }
}
