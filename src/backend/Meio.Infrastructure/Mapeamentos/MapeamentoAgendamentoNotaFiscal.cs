using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoAgendamentoNotaFiscal : IEntityTypeConfiguration<AgendamentoNotaFiscal>
{
    public void Configure(EntityTypeBuilder<AgendamentoNotaFiscal> entidade)
    {
        entidade.MapearTabelaDaEmpresa("agendamentos_nota_fiscal");
        entidade.Property(item => item.Revisao).IsConcurrencyToken();
        entidade.Property(item => item.DadosFiscaisSimulacao).HasMaxLength(4000);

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

        entidade.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(item => item.AutorizadoPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
