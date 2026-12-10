using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;

namespace Meio.Api.Seguranca;

internal sealed class ServicoSessao(
    IRepositorioAcesso acesso,
    IRepositorioCadastro cadastro,
    ConfiguracaoAuth0 configuracao,
    IDataProtectionProvider protecao,
    ClienteAuth0 cliente,
    TimeProvider relogio)
{
    private readonly IDataProtector protetor = protecao.CreateProtector("Meio.CredenciaisSessao.v1");

    public async Task<Guid?> AbrirAsync(
        IdentidadeExterna identidade, AuthenticationProperties propriedades, CancellationToken cancelamento)
    {
        var token = propriedades.GetTokenValue("access_token");
        var renovacao = propriedades.GetTokenValue("refresh_token");
        propriedades.Items.TryGetValue("inicio_fluxo", out var inicioFluxo);
        var agora = relogio.GetUtcNow();
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(renovacao)
            || !LerInstante(propriedades.GetTokenValue("expires_at"), out var expiraEm)
            || expiraEm <= agora
            || !LerInstante(inicioFluxo, out var inicio))
        {
            return null;
        }

        return await acesso.AbrirAsync(identidade, inicio, agora, usuarioId => new SessaoAcesso
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            UltimaAtividadeEm = agora,
            ExpiraEm = agora.AddMinutes(configuracao.MinutosSessao),
            TokenExpiraEm = expiraEm,
            CredencialProtegida = Proteger(new TokensAuth0(token, renovacao))
        }, cancelamento);
    }

    public async Task<(SessaoAcesso Sessao, string Token)?> PrepararAsync(Guid id, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        var sessao = await acesso.BuscarSessaoAsync(id, cancelamento);
        if (sessao is null || !Ativa(sessao, agora)
            || await cadastro.BuscarUsuarioAsync(sessao.UsuarioId, cancelamento) is null)
        {
            return null;
        }

        if (sessao.TokenExpiraEm <= agora.AddSeconds(30))
        {
            try
            {
                if (!await acesso.RenovarAsync(id, RenovarAsync, cancelamento))
                {
                    return null;
                }
            }
            catch (HttpRequestException)
            {
                return null;
            }
            catch (OperationCanceledException) when (!cancelamento.IsCancellationRequested)
            {
                return null;
            }

            sessao = await acesso.BuscarSessaoAsync(id, cancelamento);
        }

        return sessao is not null && Ativa(sessao, relogio.GetUtcNow())
            && LerCredenciais(sessao) is { } credenciais
            ? (sessao, credenciais.Acesso)
            : null;
    }

    public async Task RevogarCredencialAsync(SessaoAcesso sessao, CancellationToken cancelamento)
    {
        var credenciais = LerCredenciais(sessao);
        if (credenciais is null || await cliente.RevogarAsync(credenciais.Renovacao, cancelamento))
        {
            await acesso.LimparCredencialAsync(sessao.Id, cancelamento);
        }
    }

    private async Task<bool> RenovarAsync(SessaoAcesso sessao, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        if (!Ativa(sessao, agora))
        {
            return false;
        }

        if (sessao.TokenExpiraEm > agora.AddSeconds(30))
        {
            return true;
        }

        var anterior = LerCredenciais(sessao);
        var resposta = anterior is null ? null : await cliente.RenovarAsync(anterior.Renovacao, cancelamento);
        if (resposta?.Acesso is not { Length: > 0 } novoToken
            || resposta.Renovacao is not { Length: > 0 } novaRenovacao
            || resposta.ExpiraEmSegundos <= 0)
        {
            sessao.RevogadaEm = agora;
            return false;
        }

        sessao.CredencialProtegida = Proteger(new TokensAuth0(novoToken, novaRenovacao));
        sessao.TokenExpiraEm = agora.AddSeconds(resposta.ExpiraEmSegundos);
        return true;
    }

    public bool Ativa(SessaoAcesso sessao, DateTimeOffset agora)
    {
        return sessao.RevogadaEm is null
            && sessao.ExpiraEm > agora
            && sessao.UltimaAtividadeEm.AddMinutes(configuracao.MinutosInatividade) > agora;
    }

    private string Proteger(TokensAuth0 tokens) => protetor.Protect(JsonSerializer.Serialize(tokens));

    private TokensAuth0? LerCredenciais(SessaoAcesso sessao)
    {
        if (sessao.CredencialProtegida.Length == 0)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<TokensAuth0>(protetor.Unprotect(sessao.CredencialProtegida));
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool LerInstante(string? valor, out DateTimeOffset instante)
    {
        return DateTimeOffset.TryParseExact(valor, "o", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out instante);
    }
}
