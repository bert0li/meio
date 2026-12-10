using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoSolicitacaoEmpresaMei : IEntityTypeConfiguration<SolicitacaoEmpresaMei>
{
    public void Configure(EntityTypeBuilder<SolicitacaoEmpresaMei> entidade)
    {
        entidade.MapearTabela("solicitacoes_empresa_mei", item => item.Id);
        entidade.HasIndex(item => item.UsuarioId).IsUnique();
        entidade.HasIndex(item => new { item.Situacao, item.AtualizadaEm });
        entidade.Property(item => item.Cnpj).HasMaxLength(14);
        entidade.Property(item => item.Motivo).HasMaxLength(500);
        entidade.HasOne<Usuario>().WithMany().HasForeignKey(item => item.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        entidade.HasOne<Empresa>().WithMany().HasForeignKey(item => item.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        entidade.HasOne<Triagem>().WithMany().HasForeignKey(item => item.TriagemId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MapeamentoCheckoutMensalMei : IEntityTypeConfiguration<CheckoutMensalMei>
{
    public void Configure(EntityTypeBuilder<CheckoutMensalMei> entidade)
    {
        entidade.MapearTabelaDaEmpresa("checkouts_mensais_mei");
        entidade.HasIndex(item => item.ReferenciaAsaas).IsUnique();
        entidade.HasIndex(item => new { item.EmpresaId, item.CriadoEm });
        entidade.Property(item => item.ReferenciaAsaas).HasMaxLength(100);
        entidade.Property(item => item.Endereco).HasMaxLength(2048);
    }
}
