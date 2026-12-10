using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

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
