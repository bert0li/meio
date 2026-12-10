using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoAgendamentoNotaFiscal : IEntityTypeConfiguration<AgendamentoNotaFiscal>
{
    public void Configure(EntityTypeBuilder<AgendamentoNotaFiscal> entidade)
    {
        entidade.MapearTabelaDaEmpresa("agendamentos_nota_fiscal");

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
