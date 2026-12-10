using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoGuiaDas : IEntityTypeConfiguration<GuiaDas>
{
    public void Configure(EntityTypeBuilder<GuiaDas> entidade)
    {
        entidade.MapearTabelaDaEmpresa("guias_das");

        entidade.HasOne<CompetenciaDas>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.CompetenciaDasId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<Documento>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.DocumentoId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasAlternateKey(item => new { item.EmpresaId, item.CompetenciaDasId, item.Id });
        entidade.HasIndex(item => new { item.EmpresaId, item.IdentificadorOficial }).IsUnique();
    }
}
