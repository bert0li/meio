using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoPagamentoDas : IEntityTypeConfiguration<PagamentoDas>
{
    public void Configure(EntityTypeBuilder<PagamentoDas> entidade)
    {
        entidade.MapearTabelaDaEmpresa("pagamentos_das");

        entidade.HasOne<CompetenciaDas>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.CompetenciaDasId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<GuiaDas>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.CompetenciaDasId, item.GuiaDasId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.CompetenciaDasId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => new { item.EmpresaId, item.IdentificadorOficial }).IsUnique();
    }
}
