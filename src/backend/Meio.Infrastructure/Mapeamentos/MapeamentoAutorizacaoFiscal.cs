using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoAutorizacaoFiscal : IEntityTypeConfiguration<AutorizacaoFiscal>
{
    public void Configure(EntityTypeBuilder<AutorizacaoFiscal> entidade)
    {
        entidade.MapearTabelaDaEmpresa("autorizacoes_fiscais");
        entidade.HasIndex(item => new { item.EmpresaId, item.Finalidade, item.ConfirmadaEm });
    }
}
