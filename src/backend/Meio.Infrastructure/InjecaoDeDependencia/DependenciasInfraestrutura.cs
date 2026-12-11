using Meio.Application.Interfaces.Persistencia;
using Meio.Infrastructure.Dados;
using Meio.Infrastructure.Repositorios;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Meio.Infrastructure.InjecaoDeDependencia;

public static class DependenciasInfraestrutura
{
    public static void AdicionarInfraestrutura(this IServiceCollection servicos, string assemblyMigracoes)
    {
        servicos.AddDbContext<ContextoBancoMeio>((provedor, opcoes) =>
        {
            var configuracao = provedor.GetRequiredService<IConfiguration>();
            opcoes.UsarMySqlMeio(configuracao.GetConnectionString("DefaultConnection")!, assemblyMigracoes);
        });

        servicos.AddScoped<IRepositorioAcesso, RepositorioAcesso>();
        servicos.AddScoped<IRepositorioCadastro, RepositorioCadastro>();
        servicos.AddScoped<IRepositorioDasSimulado, RepositorioDasSimulado>();
        servicos.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
        servicos.AddScoped(typeof(IRepositorioDaEmpresa<>), typeof(RepositorioDaEmpresa<>));
    }
}
