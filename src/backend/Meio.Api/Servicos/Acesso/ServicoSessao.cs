using System.Security.Cryptography;
using System.Text;
using Meio.Api.Configuracoes;
using Meio.Api.Seguranca;
using Meio.Application.Dtos.Acesso;
using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Meio.Api.Servicos.Acesso;

internal sealed class ServicoSessao(
    IRepositorioAcesso acesso,
    IRepositorioCadastro cadastro,
    UserManager<ContaIdentidade> contas,
    SignInManager<ContaIdentidade> identidade,
    ConfiguracaoIdentidade configuracao,
    EmissorMeio emissor,
    TimeProvider relogio)
{
    private const string PrefixoHash = "sha256:";

    public async Task<TokensAcessoDto?> EntrarAsync(string email, string senha, CancellationToken cancelamento)
    {
        var inicio = relogio.GetUtcNow();
        var conta = ServicoContas.EmailValido(email) && senha.Length is > 0 and <= 128
            ? await contas.FindByEmailAsync(email)
            : null;
        if (conta is null || !(await identidade.CheckPasswordSignInAsync(conta, senha, lockoutOnFailure: true)).Succeeded)
        {
            return null;
        }

        var agora = relogio.GetUtcNow();
        var id = Guid.NewGuid();
        var renovacao = CriarRenovacao(id);
        var sessao = new SessaoAcesso
        {
            Id = id,
            UsuarioId = conta.Id,
            UltimaAtividadeEm = agora,
            ExpiraEm = agora.AddMinutes(configuracao.MinutosSessao),
            TokenExpiraEm = agora.AddMinutes(configuracao.MinutosAcesso),
            CredencialProtegida = CalcularHash(renovacao)
        };
        return await acesso.AbrirAsync(conta.Id, inicio, agora, _ => sessao, cancelamento) is not null
            ? CriarResposta(sessao, renovacao, agora)
            : null;
    }

    public async Task<TokensAcessoDto?> RenovarAsync(string renovacao, CancellationToken cancelamento)
    {
        if (!LerSessao(renovacao, out var id)
            || await acesso.BuscarSessaoAsync(id, cancelamento) is not { } atual
            || await cadastro.BuscarUsuarioAsync(atual.UsuarioId, cancelamento) is not { EmailConfirmadoEm: not null })
        {
            return null;
        }

        var hash = CalcularHash(renovacao);
        TokensAcessoDto? resposta = null;
        var renovada = await acesso.RenovarAsync(id, (sessao, _) =>
        {
            var agora = relogio.GetUtcNow();
            if (!Ativa(sessao, agora)
                || !CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(hash), Encoding.ASCII.GetBytes(sessao.CredencialProtegida)))
            {
                return Task.FromResult(false);
            }

            var novaRenovacao = CriarRenovacao(id);
            var expiraEm = agora.AddMinutes(configuracao.MinutosAcesso);
            sessao.CredencialProtegida = CalcularHash(novaRenovacao);
            sessao.TokenExpiraEm = expiraEm < sessao.ExpiraEm ? expiraEm : sessao.ExpiraEm;
            sessao.UltimaAtividadeEm = agora;
            resposta = CriarResposta(sessao, novaRenovacao, agora);
            return Task.FromResult(true);
        }, cancelamento);

        return renovada ? resposta : null;
    }

    public bool Ativa(SessaoAcesso sessao, DateTimeOffset agora)
    {
        return sessao.RevogadaEm is null && sessao.ExpiraEm > agora
            && sessao.UltimaAtividadeEm.AddMinutes(configuracao.MinutosInatividade) > agora
            && sessao.CredencialProtegida.StartsWith(PrefixoHash, StringComparison.Ordinal);
    }

    private TokensAcessoDto CriarResposta(SessaoAcesso sessao, string renovacao, DateTimeOffset agora)
    {
        return new TokensAcessoDto(emissor.Emitir(sessao.UsuarioId, sessao.Id, agora, sessao.TokenExpiraEm),
            renovacao, sessao.TokenExpiraEm, sessao.ExpiraEm, configuracao.MinutosInatividade);
    }

    private static bool LerSessao(string renovacao, out Guid id)
    {
        id = Guid.Empty;
        return renovacao.Length == 76 && renovacao[32] == '.'
            && Guid.TryParseExact(renovacao.AsSpan(0, 32), "N", out id);
    }

    private static string CriarRenovacao(Guid id)
    {
        return id.ToString("N") + "." + WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    }

    private static string CalcularHash(string renovacao)
    {
        return PrefixoHash + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(renovacao)));
    }
}
