using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoAssinatura : IEntityTypeConfiguration<Assinatura>
{
    public void Configure(EntityTypeBuilder<Assinatura> entidade)
    {
        entidade.MapearTabelaDaEmpresa("assinaturas");
        entidade.HasIndex(item => item.ReferenciaProvedor).IsUnique();
    }
}
