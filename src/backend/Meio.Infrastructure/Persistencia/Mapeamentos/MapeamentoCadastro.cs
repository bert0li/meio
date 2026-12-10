using System.Text.Json;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal static class MapeamentoCadastro
{
    public static void Configurar(ModelBuilder modelo)
    {
        var usuario = modelo.Tabela<Usuario>("usuarios");
        usuario.Property(item => item.Email).HasMaxLength(254);
        usuario.HasIndex(item => item.Email).IsUnique();
        usuario.Property<string>("SenhaProtegida").HasMaxLength(512);

        usuario.Property(item => item.EmissorIdentidade).HasMaxLength(255).UseCollation("utf8mb4_bin");
        usuario.Property(item => item.SujeitoIdentidade).HasMaxLength(255).UseCollation("utf8mb4_bin");
        usuario.HasIndex(item => new { item.EmissorIdentidade, item.SujeitoIdentidade }).IsUnique();

        var sessao = modelo.Tabela<SessaoAcesso>("sessoes_acesso");
        sessao.Referencia<Usuario>(nameof(SessaoAcesso.UsuarioId));
        sessao.Property(item => item.CredencialProtegida).HasColumnType("longtext").Metadata.SetMaxLength(null);
        sessao.HasIndex(item => new { item.UsuarioId, item.RevogadaEm });

        var empresa = modelo.Tabela<Empresa>("empresas");
        empresa.Property(item => item.Cnpj).HasMaxLength(14);
        empresa.HasIndex(item => item.Cnpj).IsUnique();

        var vinculo = modelo.Tabela<VinculoEmpresa>("vinculos_empresa", porEmpresa: true);
        vinculo.Referencia<Usuario>(nameof(VinculoEmpresa.UsuarioId));
        vinculo.HasIndex(item => new { item.UsuarioId, item.EmpresaId }).IsUnique();

        var autorizacao = modelo.Tabela<AutorizacaoFiscal>("autorizacoes_fiscais", porEmpresa: true);
        autorizacao.HasIndex(item => new { item.EmpresaId, item.Finalidade, item.ConfirmadaEm });

        var convite = modelo.Tabela<Convite>("convites", porEmpresa: true);
        convite.Referencia<Usuario>(nameof(Convite.EmitidoPorUsuarioId));

        var triagem = modelo.Tabela<Triagem>("triagens");
        triagem.Referencia<Usuario>(nameof(Triagem.UsuarioId));
        triagem.Referencia<Empresa>(nameof(Triagem.EmpresaId));
        triagem.HasIndex(item => new { item.UsuarioId, item.AvaliadaEm });
        triagem.Property(item => item.DadosAvaliados)
            .HasConversion(
                dados => JsonSerializer.Serialize(dados, (JsonSerializerOptions?)null),
                texto => JsonSerializer.Deserialize<DadosEmpresa>(texto, (JsonSerializerOptions?)null)!)
            .HasColumnType("json");
        var pendencias = triagem.Property(item => item.Pendencias)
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
