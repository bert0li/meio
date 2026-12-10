using System.Linq.Expressions;
using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal static class MapeamentoEntidade
{
    public static void MapearTabela<T>(
        this EntityTypeBuilder<T> entidade,
        string nome,
        Expression<Func<T, Guid>> identificador) where T : class
    {
        entidade.ToTable(nome);
        var chave = entidade.Property(identificador).ValueGeneratedNever();
        entidade.HasKey(chave.Metadata.Name);
    }

    public static void MapearTabelaDaEmpresa<T>(this EntityTypeBuilder<T> entidade, string nome)
        where T : class, IEntidadeDaEmpresa
    {
        entidade.MapearTabela(nome, item => item.Id);
        entidade.HasAlternateKey(item => new { item.EmpresaId, item.Id });
        entidade.HasOne<Empresa>()
            .WithMany()
            .HasForeignKey(item => item.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
