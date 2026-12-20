using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoNotaFiscal : IEntityTypeConfiguration<NotaFiscal>
{
    public void Configure(EntityTypeBuilder<NotaFiscal> entidade)
    {
        entidade.MapearTabelaDaEmpresa("notas_fiscais");

        entidade.HasOne<PedidoNotaFiscal>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.PedidoNotaFiscalId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<Documento>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.DocumentoPdfId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<Documento>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.DocumentoXmlId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => new { item.EmpresaId, item.PedidoNotaFiscalId }).IsUnique();
        entidade.HasIndex(item => item.ChaveAcesso).IsUnique();
        entidade.Property(item => item.MotivoCancelamento).HasMaxLength(500);
    }
}
