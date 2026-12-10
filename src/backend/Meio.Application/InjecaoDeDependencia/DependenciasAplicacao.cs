using Meio.Application.Mapeamentos;
using Meio.Application.Servicos.Mei;
using Meio.Application.Servicos.Regras;
using Meio.Domain.Regras;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Meio.Application.InjecaoDeDependencia;

public static class DependenciasAplicacao
{
    public static void AdicionarAplicacao(this IServiceCollection servicos)
    {
        servicos.AddOptions<ConjuntoRegrasNegocio>()
            .BindConfiguration("RegrasDeNegocio")
            .Validate(regras => regras.EhValido(), "A revisão ou os parâmetros das regras de negócio são inválidos.")
            .ValidateOnStart();
        servicos.AddSingleton(provedor => provedor.GetRequiredService<IOptions<ConjuntoRegrasNegocio>>().Value);

        servicos.AddAutoMapper(_ => { }, typeof(PerfilMapeamentoMei));
        servicos.AddSingleton<RegrasFiscais>();
        servicos.AddSingleton<RegrasOperacionais>();
        servicos.AddSingleton<SimuladorRegrasFiscais>();
        servicos.AddSingleton<SimuladorRegrasOperacionais>();
        servicos.AddScoped(typeof(ServicoConsultaMei<>));
        servicos.AddScoped<ServicoCadastroMei>();
        servicos.AddScoped<ServicoNotasMei>();
        servicos.AddScoped<ServicoDasMei>();
        servicos.AddScoped<ServicoConvitesMei>();
    }
}
