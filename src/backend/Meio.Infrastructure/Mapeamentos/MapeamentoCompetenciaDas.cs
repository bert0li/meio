using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoCompetenciaDas : IEntityTypeConfiguration<CompetenciaDas>
{
    public void Configure(EntityTypeBuilder<CompetenciaDas> entidade)
    {
        entidade.MapearTabelaDaEmpresa("competencias_das");
        entidade.HasIndex(item => new { item.EmpresaId, item.MesReferencia }).IsUnique();
    }
}
