using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoCobrancaAssinatura : IEntityTypeConfiguration<CobrancaAssinatura>
{
    public void Configure(EntityTypeBuilder<CobrancaAssinatura> entidade)
    {
        entidade.MapearTabelaDaEmpresa("cobrancas_assinatura");

        entidade.HasOne<Assinatura>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.AssinaturaId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => item.ReferenciaProvedor).IsUnique();
    }
}
