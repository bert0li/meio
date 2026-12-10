using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Meio.Api.Configuracoes;
using Meio.Domain.Entidade;
using Microsoft.Extensions.Options;

namespace Meio.Api.Servicos.Entrada;

internal sealed class ClienteAsaas(HttpClient cliente, IOptions<ConfiguracaoAsaas> opcoes)
{
    private static readonly TimeZoneInfo FusoBrasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    private readonly ConfiguracaoAsaas configuracao = opcoes.Value;
    private const string MiniaturaMeio =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";

    public async Task<RespostaCheckoutAsaas?> CriarAsync(CheckoutMensalMei checkout, CancellationToken cancelamento)
    {
        var retorno = configuracao.OrigemRetorno.TrimEnd('/') + "/painel";
        var data = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(checkout.CriadoEm, FusoBrasil).DateTime);
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "checkouts")
        {
            Content = JsonContent.Create(new
            {
                billingTypes = new[] { "CREDIT_CARD" },
                chargeTypes = new[] { "RECURRENT" },
                minutesToExpire = 30,
                externalReference = checkout.Id.ToString("D"),
                callback = new
                {
                    successUrl = retorno,
                    cancelUrl = retorno,
                    expiredUrl = retorno
                },
                items = new[]
                {
                    new { name = "Meio Mensal", description = "Assinatura mensal do Meio", quantity = 1,
                        value = checkout.Valor, imageBase64 = MiniaturaMeio }
                },
                subscription = new
                {
                    cycle = "MONTHLY",
                    nextDueDate = data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                }
            })
        };
        requisicao.Headers.Add("access_token", configuracao.ChaveApi);
        requisicao.Headers.UserAgent.ParseAdd("Meio/1.0");

        using var resposta = await cliente.SendAsync(requisicao, cancelamento);
        if (resposta.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized
            or HttpStatusCode.Forbidden or HttpStatusCode.UnprocessableEntity)
        {
            return null;
        }

        resposta.EnsureSuccessStatusCode();
        var dados = await resposta.Content.ReadFromJsonAsync<RespostaCheckoutAsaas>(cancelamento);
        return dados is { Id.Length: > 0 and <= 100 }
            ? dados
            : throw new InvalidDataException("O Asaas não retornou o identificador do checkout.");
    }

    public string ObterEndereco(string referencia, string? enderecoRetornado)
    {
        if (Uri.TryCreate(enderecoRetornado, UriKind.Absolute, out var endereco)
            && endereco.Scheme == Uri.UriSchemeHttps && endereco.IsDefaultPort && endereco.UserInfo.Length == 0
            && (configuracao.Sandbox ? endereco.Host == "sandbox.asaas.com"
                : endereco.Host is "asaas.com" or "www.asaas.com"))
        {
            return endereco.AbsoluteUri;
        }

        var origem = configuracao.Sandbox ? "https://sandbox.asaas.com" : "https://asaas.com";
        return origem + "/checkoutSession/show?id=" + Uri.EscapeDataString(referencia);
    }
}

internal sealed record RespostaCheckoutAsaas(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("link")] string? Endereco = null);

internal sealed record NotificacaoAsaas(
    [property: JsonPropertyName("event")] string? Evento = null,
    [property: JsonPropertyName("checkout")] CheckoutNotificadoAsaas? Checkout = null,
    [property: JsonPropertyName("payment")] CobrancaNotificadaAsaas? Cobranca = null);

internal sealed record CheckoutNotificadoAsaas(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("externalReference")] string? ReferenciaExterna = null,
    [property: JsonPropertyName("status")] string? Situacao = null);

internal sealed record CobrancaNotificadaAsaas(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("subscription")] string? Assinatura = null,
    [property: JsonPropertyName("checkoutSession")] string? Checkout = null,
    [property: JsonPropertyName("value")] decimal Valor = 0,
    [property: JsonPropertyName("dueDate")] DateOnly? Vencimento = null);
