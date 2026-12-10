using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoEventoNotaFiscal : IEntityTypeConfiguration<EventoNotaFiscal>
{
    public void Configure(EntityTypeBuilder<EventoNotaFiscal> entidade)
    {
        entidade.MapearTabelaDaEmpresa("eventos_nota_fiscal");

        entidade.HasOne<NotaFiscal>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.NotaFiscalId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => new { item.EmpresaId, item.NotaFiscalId, item.RegistradoEm });
    }
}
