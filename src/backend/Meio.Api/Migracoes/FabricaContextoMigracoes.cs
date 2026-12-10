using Meio.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Meio.Api.Migracoes;

/// <summary>Cria o contexto sem inicializar a API, inclusive no bundle de migrações.</summary>
public sealed class FabricaContextoMigracoes : IDesignTimeDbContextFactory<ContextoBancoMeio>
{
    /// <summary>Lê a conexão usada pelas ferramentas do EF Core.</summary>
    public ContextoBancoMeio CreateDbContext(string[] args)
    {
        var configuracao = new ConfigurationBuilder();
        if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
        {
            configuracao.AddUserSecrets<Program>(optional: true);
        }

        configuracao.AddEnvironmentVariables().AddCommandLine(args);
        return Criar(configuracao.Build().GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection."));
    }

    internal static ContextoBancoMeio Criar(string conexao)
    {
        var opcoes = new DbContextOptionsBuilder<ContextoBancoMeio>().UseMySQL(conexao).Options;
        return new ContextoBancoMeio(opcoes);
    }
}
