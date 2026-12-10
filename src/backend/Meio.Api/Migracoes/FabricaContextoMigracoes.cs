using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Migracoes;

/// <summary>Cria o contexto sem inicializar a API, inclusive no bundle de migrações.</summary>
public sealed class FabricaContextoMigracoes : IDesignTimeDbContextFactory<ContextoBancoMeio>
{
    internal static string NomeAssemblyMigracoes { get; } = typeof(FabricaContextoMigracoes).Assembly.GetName().Name!;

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
        var opcoes = new DbContextOptionsBuilder<ContextoBancoMeio>();
        opcoes.UsarMySqlMeio(conexao, NomeAssemblyMigracoes);
        return new ContextoBancoMeio(opcoes.Options);
    }
}
