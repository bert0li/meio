using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoAssinatura : IEntityTypeConfiguration<Assinatura>
{
    public void Configure(EntityTypeBuilder<Assinatura> entidade)
    {
        entidade.MapearTabelaDaEmpresa("assinaturas");
        entidade.HasIndex(item => item.ReferenciaProvedor).IsUnique();
    }
}
