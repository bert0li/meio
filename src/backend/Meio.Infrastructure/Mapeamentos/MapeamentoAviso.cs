using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoAviso : IEntityTypeConfiguration<Aviso>
{
    public void Configure(EntityTypeBuilder<Aviso> entidade)
    {
        entidade.MapearTabelaDaEmpresa("avisos");
        entidade.Property(item => item.Mensagem).HasMaxLength(1000);
        entidade.HasIndex(item => new { item.EmpresaId, item.GeradoEm });
        entidade.Property(item => item.Atalho).HasMaxLength(50);
        entidade.Property(item => item.Referencia).HasMaxLength(100);
        entidade.HasIndex(item => new { item.EmpresaId, item.Codigo, item.Referencia });
    }
}
