using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Meio.Api.Migracoes;

internal static class MigracaoPublicacao
{
    public const string Conferir = "--conferir-migracoes";
    public const string Aplicar = "--aplicar-migracoes";
    private const string Manifesto = "riscos-migracoes.json";

    public static async Task<int> ExecutarAsync(bool aplicar)
    {
        try
        {
            var conexao = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
            var revisao = Environment.GetEnvironmentVariable("MEIO_REVISAO_IMAGEM");
            var ambiente = Environment.GetEnvironmentVariable("MEIO_AMBIENTE");
            if (string.IsNullOrWhiteSpace(conexao) || string.IsNullOrWhiteSpace(revisao)
                || string.IsNullOrWhiteSpace(ambiente))
            {
                Console.Error.WriteLine("Configure a conexão, a revisão da imagem e o ambiente de publicação.");
                return 1;
            }

            var dados = new MySqlConnectionStringBuilder(conexao) { Pooling = false };
            await using var bloqueio = new MySqlConnection(dados.ConnectionString);
            await bloqueio.OpenAsync();
            var chave = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dados.Database)));
            await using var comando = new MySqlCommand("SELECT GET_LOCK(@chave, 30)", bloqueio) { CommandTimeout = 35 };
            comando.Parameters.AddWithValue("@chave", chave);
            if (Convert.ToInt32(await comando.ExecuteScalarAsync()) != 1)
            {
                Console.Error.WriteLine("Outro migrador está em execução ou o bloqueio não pôde ser obtido.");
                return 1;
            }

            // A conexão permanece aberta até o bundle terminar. O MySQL libera o bloqueio ao fechá-la.
            await using var banco = FabricaContextoMigracoes.Criar(conexao);
            var conhecidas = banco.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
            var aplicadas = (await banco.Database.GetAppliedMigrationsAsync()).ToHashSet(StringComparer.Ordinal);
            if (!aplicadas.IsSubsetOf(conhecidas))
            {
                Console.Error.WriteLine("O banco contém migrações ausentes nesta revisão.");
                return 1;
            }

            var pendentes = conhecidas.Except(aplicadas).Order(StringComparer.Ordinal).ToArray();
            var resultado = await ConferirAsync(pendentes, revisao, ambiente, aplicar);
            if (resultado != 0 || !aplicar || pendentes.Length == 0)
            {
                return resultado;
            }

            using var processo = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(AppContext.BaseDirectory, "migrar-meio"),
                UseShellExecute = false
            }) ?? throw new InvalidOperationException("O bundle de migrações não iniciou.");
            await processo.WaitForExitAsync();
            if (processo.ExitCode != 0 || (await banco.Database.GetPendingMigrationsAsync()).Any())
            {
                Console.Error.WriteLine("Migração interrompida. Confira o esquema antes de executar novamente.");
                return 1;
            }

            Console.WriteLine("Migrações aplicadas e histórico conferido.");
            return 0;
        }
        catch (Exception excecao)
        {
            Console.Error.WriteLine($"Falha na execução de migrações ({excecao.GetType().Name}).");
            return 1;
        }
    }

    private static async Task<int> ConferirAsync(string[] pendentes, string revisao, string ambiente, bool aplicar)
    {
        if (pendentes.Length == 0)
        {
            Console.WriteLine("O esquema está atualizado.");
            return 0;
        }

        var caminho = Path.Combine(AppContext.BaseDirectory, Manifesto);
        await using var arquivo = File.OpenRead(caminho);
        var riscos = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(arquivo) ?? [];
        var exigeAprovacao = false;
        var exigeManutencao = false;
        foreach (var migracao in pendentes)
        {
            if (!riscos.TryGetValue(migracao, out var classificacao)
                || classificacao is not ("comum" or "risco" or "manutencao"))
            {
                Console.Error.WriteLine($"Migração sem classificação válida: {migracao}.");
                return 2;
            }

            Console.WriteLine($"{migracao}: {classificacao}");
            exigeAprovacao |= classificacao != "comum";
            exigeManutencao |= classificacao == "manutencao";
        }

        var aprovacao = revisao + "@" + ambiente;
        if (exigeAprovacao && Environment.GetEnvironmentVariable("MEIO_MIGRACOES_APROVADAS") != aprovacao)
        {
            Console.Error.WriteLine($"Aprovação de risco necessária para {aprovacao}.");
            return 3;
        }

        if (exigeManutencao && aplicar && Environment.GetEnvironmentVariable("MEIO_MANUTENCAO_ATIVA") != aprovacao)
        {
            Console.Error.WriteLine("Ative a janela de manutenção desta revisão antes de aplicar as migrações.");
            return 4;
        }

        return exigeManutencao && !aplicar ? 4 : 0;
    }
}
