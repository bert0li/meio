using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoLancamentoReceita : IEntityTypeConfiguration<LancamentoReceita>
{
    public void Configure(EntityTypeBuilder<LancamentoReceita> entidade)
    {
        entidade.MapearTabelaDaEmpresa("lancamentos_receita");

        entidade.HasOne<NotaFiscal>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.NotaFiscalId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => new { item.EmpresaId, item.InicioPeriodo });
        entidade.HasIndex(item => new { item.EmpresaId, item.NotaFiscalId }).IsUnique();
    }
}
