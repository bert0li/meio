using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoCompetenciaDas : IEntityTypeConfiguration<CompetenciaDas>
{
    public void Configure(EntityTypeBuilder<CompetenciaDas> entidade)
    {
        entidade.MapearTabelaDaEmpresa("competencias_das");
        entidade.HasIndex(item => new { item.EmpresaId, item.MesReferencia }).IsUnique();
    }
}
