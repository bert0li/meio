using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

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
        entidade.HasIndex(item => item.RevisaoPendente);
        entidade.Property(item => item.Descricao).HasMaxLength(500);
    }
}
