using System.Diagnostics;
using System.Net;
using System.Text.Json.Serialization;
using Meio.Api.Middleware;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Saude;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi;

namespace Meio.Api.Configuracoes;

internal static class ConfiguracaoApi
{
    public static void ConfigurarApi(this WebApplicationBuilder construtor)
    {
        construtor.Services.AddProblemDetails(opcoes =>
        {
            opcoes.CustomizeProblemDetails = contexto =>
            {
                contexto.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? contexto.HttpContext.TraceIdentifier;

                ContratoSimulacoes.PreservarNomesDosCamposNosErros(contexto);
            };
        });
        construtor.Services.AddValidation();
        construtor.Services.AddOpenApi(opcoes =>
        {
            opcoes.CreateSchemaReferenceId = ContratoSimulacoes.ObterNomeDoEsquema;
            opcoes.AddDocumentTransformer((documento, _, _) =>
            {
                documento.Info.Title = "API do Meio";
                documento.Info.Description = "Documentação local dos serviços MEI. Para rotas protegidas, entre no Meio "
                    + "no mesmo navegador ou informe um JWT pelo botão Authorize.";
                documento.Servers = [new OpenApiServer { Url = "/" }];
                documento.Components ??= new OpenApiComponents();
                documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                documento.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                };
                return Task.CompletedTask;
            });
            opcoes.AddOperationTransformer((operacao, contexto, _) =>
            {
                var metadados = contexto.Description.ActionDescriptor.EndpointMetadata;
                if (!metadados.OfType<IAllowAnonymous>().Any() && metadados.OfType<IAuthorizeData>().Any())
                {
                    const string instrucao = "Envie um JWT no cabeçalho Authorization.";
                    operacao.Security ??= [];
                    operacao.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference("Bearer", contexto.Document)] = []
                    });
                    operacao.Description = string.IsNullOrWhiteSpace(operacao.Description)
                        ? instrucao
                        : operacao.Description + "\n\n" + instrucao;
                    operacao.Responses ??= new OpenApiResponses();
                    operacao.Responses.TryAdd("401", new OpenApiResponse { Description = "Sessão ausente ou inválida." });
                    operacao.Responses.TryAdd("403", new OpenApiResponse { Description = "Acesso não autorizado." });
                }

                return Task.CompletedTask;
            });
        });
        construtor.Services.Configure<RouteHandlerOptions>(opcoes => opcoes.ThrowOnBadRequest = false);
        construtor.Services.ConfigureHttpJsonOptions(opcoes =>
        {
            opcoes.SerializerOptions.RespectRequiredConstructorParameters = true;
            opcoes.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        });

        var protecao = construtor.Services.AddDataProtection().SetApplicationName("Meio.Api");
        var diretorioChaves = construtor.Configuration["Sessao:DiretorioChaves"];
        if (!string.IsNullOrWhiteSpace(diretorioChaves))
        {
            protecao.PersistKeysToFileSystem(new DirectoryInfo(diretorioChaves));
        }

        construtor.ConfigurarAutenticacao();
        construtor.ConfigurarProtecaoApi();

        construtor.Services.AddHealthChecks()
            .AddCheck<VerificacaoProntidaoBanco>("mysql", tags: ["ready"], timeout: TimeSpan.FromSeconds(5));
        ConfigurarProxy(construtor);
    }

    private static void ConfigurarProxy(WebApplicationBuilder construtor)
    {
        if (construtor.Configuration.GetValue<bool>("FORWARDEDHEADERS_ENABLED"))
        {
            throw new InvalidOperationException("Use SegurancaApi:ProxyConfiavel para indicar o proxy reverso explicitamente.");
        }

        construtor.Services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((opcoes, configuracao) =>
        {
            var proxyConfiavel = configuracao["SegurancaApi:ProxyConfiavel"];
            if (string.IsNullOrWhiteSpace(proxyConfiavel))
            {
                return;
            }

            if (!IPAddress.TryParse(proxyConfiavel, out var enderecoProxy))
            {
                throw new InvalidOperationException("SegurancaApi:ProxyConfiavel deve conter o IP do proxy reverso.");
            }

            opcoes.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            opcoes.ForwardLimit = 1;
            opcoes.RequireHeaderSymmetry = true;
            opcoes.KnownIPNetworks.Clear();
            opcoes.KnownProxies.Clear();
            opcoes.KnownProxies.Add(enderecoProxy);
        });
    }
}
