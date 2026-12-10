using System.Net;
using System.Text.Json.Serialization;

namespace Meio.Api.Seguranca;

internal sealed record TokensAuth0(string Acesso, string Renovacao);

internal sealed record RespostaRenovacao(
    [property: JsonPropertyName("access_token")] string? Acesso,
    [property: JsonPropertyName("refresh_token")] string? Renovacao,
    [property: JsonPropertyName("expires_in")] int ExpiraEmSegundos);

internal sealed class ClienteAuth0(
    HttpClient cliente,
    ConfiguracaoAuth0 configuracao,
    ILogger<ClienteAuth0> registros)
{
    public async Task<RespostaRenovacao?> RenovarAsync(string renovacao, CancellationToken cancelamento)
    {
        using var corpo = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = configuracao.ClienteId,
            ["client_secret"] = configuracao.SegredoCliente,
            ["refresh_token"] = renovacao
        });
        using var resposta = await cliente.PostAsync("oauth/token", corpo, cancelamento);
        if (resposta.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            return null;
        }

        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadFromJsonAsync<RespostaRenovacao>(cancelamento);
    }

    public async Task<bool> RevogarAsync(string renovacao, CancellationToken cancelamento)
    {
        using var corpo = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = configuracao.ClienteId,
            ["client_secret"] = configuracao.SegredoCliente,
            ["token"] = renovacao
        });
        try
        {
            using var resposta = await cliente.PostAsync("oauth/revoke", corpo, cancelamento);
            if (resposta.IsSuccessStatusCode)
            {
                return true;
            }

            registros.LogWarning("O Auth0 recusou a revogação de um token. Status {Status}.", resposta.StatusCode);
        }
        catch (HttpRequestException)
        {
            registros.LogWarning("O Auth0 está indisponível para revogação de um token.");
        }
        catch (OperationCanceledException) when (!cancelamento.IsCancellationRequested)
        {
            registros.LogWarning("O Auth0 excedeu o tempo para revogação de um token.");
        }

        return false;
    }
}
