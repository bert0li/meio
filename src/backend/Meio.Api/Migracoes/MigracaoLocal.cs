using Meio.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Meio.Api.Migracoes;

internal static class MigracaoLocal
{
    public static async Task AplicarSeHabilitadaAsync(WebApplication aplicacao)
    {
        if (!aplicacao.Environment.IsDevelopment()
            || !aplicacao.Configuration.GetValue<bool>("Migracoes:AplicarNoInicio"))
        {
            return;
        }

        var conexao = aplicacao.Configuration.GetConnectionString("DefaultConnection");
        if (!DestinoLocalValido(conexao))
        {
            throw new InvalidOperationException("Configure o MySQL local do Meio antes de iniciar este perfil.");
        }

        await using var escopo = aplicacao.Services.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
        try
        {
            await banco.Database.MigrateAsync(aplicacao.Lifetime.ApplicationStopping);
            aplicacao.Logger.LogInformation("Migrações do MySQL local conferidas.");
        }
        catch (Exception excecao)
        {
            aplicacao.Logger.LogError("Falha na migração local. Tipo: {Tipo}.", excecao.GetType().Name);
            throw new InvalidOperationException("A API não iniciou porque o MySQL local não pôde ser migrado.");
        }
    }

    private static bool DestinoLocalValido(string? conexao)
    {
        if (string.IsNullOrWhiteSpace(conexao))
        {
            return false;
        }

        try
        {
            var dados = new MySqlConnectionStringBuilder(conexao);
            return dados.Server.ToLowerInvariant() is "localhost" or "127.0.0.1" or "::1"
                && dados.Database == "meio";
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
