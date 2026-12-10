using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoDocumento : IEntityTypeConfiguration<Documento>
{
    public void Configure(EntityTypeBuilder<Documento> entidade)
    {
        entidade.MapearTabelaDaEmpresa("documentos");
        entidade.HasIndex(item => new { item.EmpresaId, item.ChaveArmazenamento }).IsUnique();
    }
}
