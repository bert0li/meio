using Meio.Api.Ajuda;
using Meio.Api.Configuracoes;
using Meio.Api.Middleware;
using Meio.Api.Rotas.Mei;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Entrada;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Meio.Api.Rotas.Ajuda;

internal static class RotasAjuda
{
    public static void MapearAjudaPublica(this WebApplication aplicacao) =>
        aplicacao.MapGet("/api/ajuda/publica", (HttpContext http) => Responder(http, "publico"))
            .AllowAnonymous().WithTags("Manuais do Meio")
            .WithSummary("Lista os manuais disponíveis antes do login.");

    public static void MapearAjuda(this WebApplication aplicacao)
    {
        var grupo = aplicacao.MapGroup("/api/ajuda").WithTags("Manuais do Meio");
        grupo.MapGet("/titular", (HttpContext http) => Responder(http, "publico", "painel", "titular"))
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .WithSummary("Lista os manuais de acesso e cadastro da empresa.");
        grupo.MapGet("/operacao", (HttpContext http) => AutenticacaoMeio.PodeAdministrar(http.User)
                ? Responder(http, "publico", "painel", "operacao", "administracao")
                : Responder(http, "publico", "painel", "operacao"))
            .RequireAuthorization(AutenticacaoMeio.PoliticaOperacao)
            .WithSummary("Lista os manuais da operação permitidos para a conta.");
        grupo.MapGet("/empresas/{empresaId:guid}", async (
            Guid empresaId, HttpContext http, ServicoAtivacaoMei ativacao, IOptions<ConfiguracaoAsaas> asaas,
            CancellationToken cancelamento) =>
            {
                var publicos = new List<string> { "publico", "painel", "titular" };
                if (await ativacao.AcessoAtivoAsync(empresaId, cancelamento))
                {
                    IncluirAtivos(aplicacao, publicos);
                }
                else if (asaas.Value is { Habilitado: true } configuracao
                    && (!configuracao.Sandbox || FerramentasDeTeste(aplicacao)))
                {
                    publicos.Add(configuracao.Sandbox ? "asaas-teste" : "asaas");
                }

                return Responder(http, [.. publicos]);
            })
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .AddEndpointFilter<FiltroEmpresaMei>()
            .WithSummary("Lista os manuais e testes disponíveis para a empresa vinculada.");
    }

    /// <summary>
    /// Manuais e botões marcados "Somente para teste" só aparecem com <c>Painel:FerramentasDeTeste=true</c>
    /// (item 6.3 do documento de ajustes).
    /// </summary>
    private static bool FerramentasDeTeste(WebApplication aplicacao) =>
        aplicacao.Configuration.GetValue<bool>("Painel:FerramentasDeTeste");

    private static void IncluirAtivos(WebApplication aplicacao, List<string> publicos)
    {
        publicos.Add("ativo");
        if (!FerramentasDeTeste(aplicacao))
        {
            return;
        }

        if (RotasNfseSimulada.Habilitada(aplicacao.Environment, aplicacao.Configuration))
        {
            publicos.Add("nfse-teste");
        }

        if (RotasDasSimulado.Habilitada(aplicacao.Environment, aplicacao.Configuration))
        {
            publicos.Add("das-teste");
        }

        if (RotasDasTrial.Habilitada(aplicacao.Environment, aplicacao.Configuration))
        {
            publicos.Add("das-trial");
        }
    }

    private static Ok<ManualAjuda[]> Responder(HttpContext http, params string[] publicos)
    {
        http.Response.Headers.CacheControl = "no-store";
        return TypedResults.Ok(CatalogoAjuda.Consultar(publicos));
    }
}
