using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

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
