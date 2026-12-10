using System.Text.Json;
using Meio.Domain.Regras;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal sealed class MapeamentoTriagem : IEntityTypeConfiguration<Triagem>
{
    public void Configure(EntityTypeBuilder<Triagem> entidade)
    {
        entidade.MapearTabela("triagens", item => item.Id);

        entidade.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(item => item.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasOne<Empresa>()
            .WithMany()
            .HasForeignKey(item => item.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        entidade.HasIndex(item => new { item.UsuarioId, item.AvaliadaEm });
        entidade.Property(item => item.DadosAvaliados)
            .HasConversion(
                dados => JsonSerializer.Serialize(dados, (JsonSerializerOptions?)null),
                texto => JsonSerializer.Deserialize<DadosEmpresa>(texto, (JsonSerializerOptions?)null)!)
            .HasColumnType("json");
        var pendencias = entidade.Property(item => item.Pendencias)
            .HasConversion(
                itens => JsonSerializer.Serialize(itens, (JsonSerializerOptions?)null),
                texto => JsonSerializer.Deserialize<PendenciaElegibilidade[]>(texto, (JsonSerializerOptions?)null)!)
            .HasColumnType("json");

        pendencias.Metadata.SetValueComparer(new ValueComparer<IReadOnlyList<PendenciaElegibilidade>>(
            (primeira, segunda) => ReferenceEquals(primeira, segunda)
                || (primeira != null && segunda != null && primeira.SequenceEqual(segunda)),
            itens => itens.Aggregate(0, (hash, item) => HashCode.Combine(hash, item)),
            itens => itens.ToArray()));
    }
}
