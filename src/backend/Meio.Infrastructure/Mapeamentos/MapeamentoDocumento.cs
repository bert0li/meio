using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoDocumento : IEntityTypeConfiguration<Documento>
{
    public void Configure(EntityTypeBuilder<Documento> entidade)
    {
        entidade.MapearTabelaDaEmpresa("documentos");
        entidade.HasIndex(item => new { item.EmpresaId, item.ChaveArmazenamento }).IsUnique();
    }
}
