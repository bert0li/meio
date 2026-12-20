using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoPedidoNotaFiscal : IEntityTypeConfiguration<PedidoNotaFiscal>
{
    public void Configure(EntityTypeBuilder<PedidoNotaFiscal> entidade)
    {
        entidade.MapearTabelaDaEmpresa("pedidos_nota_fiscal");

        entidade.HasOne<Tomador>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.TomadorId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<ServicoPrestado>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.ServicoPrestadoId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<AgendamentoNotaFiscal>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.AgendamentoNotaFiscalId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.Property(item => item.ChaveIdempotencia).HasMaxLength(100).UseCollation("utf8mb4_bin");
        entidade.Property(item => item.DescricaoServicoNaEmissao).HasMaxLength(1000);
        entidade.Property(item => item.MotivoRejeicao).HasMaxLength(1000);
        entidade.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        entidade.Property(item => item.CodigoTributacaoNacional).HasMaxLength(6);
        entidade.Property(item => item.DocumentoTomadorNaEmissao).HasMaxLength(14);
        entidade.HasIndex(item => new { item.EmpresaId, item.ChaveIdempotencia }).IsUnique();
        entidade.HasIndex(item => new { item.EmpresaId, item.AgendamentoNotaFiscalId, item.CompetenciaAgendamento })
            .IsUnique();
        entidade.Property(item => item.Situacao).IsConcurrencyToken();
        entidade.Property(item => item.DataPrestacao).IsConcurrencyToken();
        entidade.Property(item => item.DataPrestacaoCorrigida).IsConcurrencyToken();
        entidade.HasIndex(item => new { item.Simulada, item.Situacao, item.SolicitadoEm });
        entidade.HasIndex(item => new { item.EmpresaId, item.SolicitadoEm });
    }
}
