using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoDeclaracaoAnual : IEntityTypeConfiguration<DeclaracaoAnual>
{
    public void Configure(EntityTypeBuilder<DeclaracaoAnual> entidade)
    {
        entidade.MapearTabelaDaEmpresa("declaracoes_anuais");

        entidade.HasOne<Documento>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.DocumentoReciboId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => new { item.EmpresaId, item.AnoReferencia }).IsUnique();
    }
}
