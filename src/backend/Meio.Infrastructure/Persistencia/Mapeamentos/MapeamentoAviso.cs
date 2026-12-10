using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoAviso : IEntityTypeConfiguration<Aviso>
{
    public void Configure(EntityTypeBuilder<Aviso> entidade)
    {
        entidade.MapearTabelaDaEmpresa("avisos");
        entidade.Property(item => item.Mensagem).HasMaxLength(1000);
        entidade.HasIndex(item => new { item.EmpresaId, item.GeradoEm });
    }
}
