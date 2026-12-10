using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoAutorizacaoFiscal : IEntityTypeConfiguration<AutorizacaoFiscal>
{
    public void Configure(EntityTypeBuilder<AutorizacaoFiscal> entidade)
    {
        entidade.MapearTabelaDaEmpresa("autorizacoes_fiscais");
        entidade.HasIndex(item => new { item.EmpresaId, item.Finalidade, item.ConfirmadaEm });
    }
}
