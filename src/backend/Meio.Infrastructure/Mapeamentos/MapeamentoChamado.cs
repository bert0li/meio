using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Mapeamentos;

internal sealed class MapeamentoChamado : IEntityTypeConfiguration<Chamado>
{
    public void Configure(EntityTypeBuilder<Chamado> entidade)
    {
        entidade.MapearTabelaDaEmpresa("chamados");
        entidade.HasAlternateKey(item => new { item.EmpresaId, item.Id });
        entidade.HasIndex(item => new { item.EmpresaId, item.AbertoEm });
        entidade.Property(item => item.Assunto).HasMaxLength(40);
    }
}

internal sealed class MapeamentoMensagemChamado : IEntityTypeConfiguration<MensagemChamado>
{
    public void Configure(EntityTypeBuilder<MensagemChamado> entidade)
    {
        entidade.MapearTabelaDaEmpresa("mensagens_chamado");
        entidade.HasOne<Chamado>()
            .WithMany()
            .HasForeignKey(item => new { item.EmpresaId, Id = item.ChamadoId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        entidade.Property(item => item.Texto).HasMaxLength(2000);
    }
}
