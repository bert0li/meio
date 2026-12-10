using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal static class MapeamentoEntidade
{
    public static EntityTypeBuilder<T> Tabela<T>(this ModelBuilder modelo, string tabela, bool porEmpresa = false)
        where T : class
    {
        var entidade = modelo.Entity<T>();
        entidade.ToTable(tabela);
        entidade.HasKey(nameof(Empresa.Id));
        entidade.Property<Guid>(nameof(Empresa.Id)).ValueGeneratedNever();

        if (porEmpresa)
        {
            entidade.HasAlternateKey(nameof(VinculoEmpresa.EmpresaId), nameof(Empresa.Id));
            entidade.Referencia<Empresa>(nameof(VinculoEmpresa.EmpresaId));
        }

        return entidade;
    }

    public static void Referencia<TDestino>(this EntityTypeBuilder origem, string coluna)
        where TDestino : class
    {
        origem.HasOne(typeof(TDestino)).WithMany()
            .HasForeignKey(coluna)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public static void ReferenciaDaEmpresa<TDestino>(this EntityTypeBuilder origem, string coluna)
        where TDestino : class
    {
        origem.HasOne(typeof(TDestino)).WithMany()
            .HasForeignKey(nameof(VinculoEmpresa.EmpresaId), coluna)
            .HasPrincipalKey(nameof(VinculoEmpresa.EmpresaId), nameof(Empresa.Id))
            .OnDelete(DeleteBehavior.Restrict);
    }
}
