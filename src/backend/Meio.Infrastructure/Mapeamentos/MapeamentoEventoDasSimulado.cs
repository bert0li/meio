using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoEventoDasSimulado : IEntityTypeConfiguration<EventoDasSimulado>
{
    public void Configure(EntityTypeBuilder<EventoDasSimulado> entidade)
    {
        entidade.MapearTabelaDaEmpresa("eventos_das_simulado");
        entidade.HasIndex(evento => new { evento.EmpresaId, evento.MesReferencia, evento.Revisao }).IsUnique();
        entidade.Property(evento => evento.Tipo).HasConversion<string>().HasMaxLength(32);
    }
}
