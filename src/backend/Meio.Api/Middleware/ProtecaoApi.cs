using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Meio.Api.Configuracoes;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Meio.Api.Middleware;

internal static class ProtecaoApi
{
    public const string PoliticaCors = "origens-do-meio";
    private const int TamanhoMaximoCorpo = 256 * 1024;

    public static void ConfigurarProtecaoApi(this WebApplicationBuilder construtor)
    {
        construtor.Services.AddOptions<ConfiguracaoSegurancaApi>()
            .BindConfiguration("SegurancaApi")
            .Validate(configuracao => configuracao.Valida(),
                "Configure limites positivos e origens HTTPS exatas, sem caminhos ou curingas.")
            .ValidateOnStart();

        construtor.WebHost.ConfigureKestrel(opcoes =>
        {
            opcoes.AddServerHeader = false;
            opcoes.Limits.MaxRequestBodySize = TamanhoMaximoCorpo;
            opcoes.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
        });

        construtor.Services.AddHsts(opcoes => opcoes.MaxAge = TimeSpan.FromDays(30));
        construtor.Services.AddCors();
        construtor.Services.AddOptions<CorsOptions>()
            .Configure<IOptions<ConfiguracaoSegurancaApi>>((opcoes, configuracao) =>
            {
                opcoes.AddPolicy(PoliticaCors, politica => politica
                    .WithOrigins(configuracao.Value.OrigensCorsPermitidas)
                    .WithMethods("GET", "HEAD", "POST", "PATCH")
                    .WithHeaders("Content-Type", "Authorization")
                    .WithExposedHeaders("Retry-After"));
            });

        construtor.Services.AddRateLimiter(_ => { });
        construtor.Services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<ConfiguracaoSegurancaApi>>((opcoes, configuracao) =>
            {
                opcoes.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                opcoes.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, (string Grupo, string Ip)>(
                    contexto => ObterParticao(contexto, configuracao.Value));
                opcoes.OnRejected = ResponderLimiteAsync;
            });
    }

    public static async Task AplicarAsync(HttpContext contexto, RequestDelegate proximo)
    {
        var resposta = contexto.Response;
        resposta.Headers.XContentTypeOptions = "nosniff";
        resposta.Headers["Referrer-Policy"] = "no-referrer";
        resposta.Headers.XFrameOptions = "DENY";
        resposta.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        resposta.Headers.TryAdd("Content-Security-Policy",
            "default-src 'none'; frame-ancestors 'none'; base-uri 'none'");

        var caminho = contexto.Request.Path;
        var painel = caminho.StartsWithSegments("/painel") || caminho.StartsWithSegments("/operacao");
        if (caminho == "/" || painel)
        {
            resposta.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'self'; font-src 'self'; "
                + "img-src 'self' data:; frame-ancestors 'none'; base-uri 'none'; form-action 'none'; "
                + "script-src 'self'; connect-src 'self'";
        }

        if (caminho.StartsWithSegments("/identidade"))
        {
            resposta.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'self'; font-src 'self'; "
                + "frame-ancestors 'none'; base-uri 'none'; form-action 'self'; script-src 'self'; connect-src 'self'";
        }

        if (painel || caminho.StartsWithSegments("/api") || caminho.StartsWithSegments("/acesso")
            || caminho.StartsWithSegments("/identidade"))
        {
            resposta.Headers.CacheControl = "no-store";
        }

        if (!contexto.Request.IsHttps
            && contexto.RequestServices.GetRequiredService<IWebHostEnvironment>().IsProduction()
            && caminho != "/health/live" && caminho != "/health/ready")
        {
            await Results.Problem("Use HTTPS para acessar o Meio.", statusCode: 400).ExecuteAsync(contexto);
            return;
        }

        if (contexto.Request.ContentLength > TamanhoMaximoCorpo)
        {
            await Results.Problem("O corpo da requisição excede o limite permitido.", statusCode: 413)
                .ExecuteAsync(contexto);
            return;
        }

        await proximo(contexto);
    }

    private static RateLimitPartition<(string Grupo, string Ip)> ObterParticao(
        HttpContext contexto, ConfiguracaoSegurancaApi configuracao)
    {
        var caminho = contexto.Request.Path;
        if (caminho == "/health/live")
        {
            return RateLimitPartition.GetNoLimiter(("vida", ""));
        }

        var (grupo, limite) = caminho switch
        {
            _ when caminho.StartsWithSegments("/acesso/entrar") || caminho.StartsWithSegments("/identidade")
                || caminho.StartsWithSegments("/api/acesso/entrar") || caminho.StartsWithSegments("/api/acesso/renovar")
                || caminho.StartsWithSegments("/api/acesso/alterar-senha")
                => ("login", configuracao.RequisicoesLoginPorMinuto),
            _ when caminho.StartsWithSegments("/api/operacao")
                => ("operacao", configuracao.RequisicoesOperacaoPorMinuto),
            _ when caminho == "/health/ready"
                => ("prontidao", configuracao.RequisicoesSaudePorMinuto),
            _ => ("api", configuracao.RequisicoesApiPorMinuto)
        };

        return RateLimitPartition.GetFixedWindowLimiter((grupo, ObterIp(contexto.Connection.RemoteIpAddress)),
            _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(1),
                PermitLimit = limite,
                QueueLimit = 0
            });
    }

    private static string ObterIp(IPAddress? endereco)
    {
        if (endereco is null)
        {
            return "desconhecido";
        }

        if (endereco.IsIPv4MappedToIPv6)
        {
            return endereco.MapToIPv4().ToString();
        }

        if (endereco.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
        {
            return Convert.ToHexString(endereco.GetAddressBytes().AsSpan(0, 8));
        }

        return endereco.ToString();
    }

    private static ValueTask ResponderLimiteAsync(OnRejectedContext rejeicao, CancellationToken cancelamento)
    {
        var contexto = rejeicao.HttpContext;
        if (rejeicao.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
        {
            contexto.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(espera.TotalSeconds))
                .ToString(CultureInfo.InvariantCulture);
        }

        contexto.Response.Headers.CacheControl = "no-store";
        return new ValueTask(Results.Problem("Limite de requisições atingido. Aguarde e tente novamente.",
            statusCode: StatusCodes.Status429TooManyRequests).ExecuteAsync(contexto));
    }
}
