using AutoMapper;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Security.Claims;
using Meio.Application.Persistencia;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.Extensions.Options;

namespace Meio.Api.Seguranca;

internal static class RotasAcesso
{
    public static void MapearAcesso(this WebApplication aplicacao)
    {
        var grupo = aplicacao.MapGroup("/api/acesso")
            .WithTags("Acesso")
            .RequireRateLimiting("acesso");

        grupo.MapPost("/cadastrar", CadastrarAsync).AllowAnonymous();
        grupo.MapPost("/entrar", EntrarAsync).AllowAnonymous();
        grupo.MapPost("/confirmar-email", ConfirmarAsync).AllowAnonymous();
        grupo.MapGet("/conta", ConsultarContaAsync).RequireAuthorization();
    }

    private static async Task<IResult> ConsultarContaAsync(
        ClaimsPrincipal identidade,
        IRepositorioCadastro cadastro,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        if (!Guid.TryParse(identidade.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId))
        {
            return TypedResults.Unauthorized();
        }

        var usuario = await cadastro.BuscarUsuarioAsync(usuarioId, cancelamento);
        return usuario is null
            ? TypedResults.Unauthorized()
            : TypedResults.Ok(mapeador.Map<ContaAcessoDto>(usuario));
    }

    private static async Task<IResult> CadastrarAsync(
        RequisicaoCadastro requisicao,
        ServicoAcesso servico,
        ConfirmacaoEmail confirmacao,
        IOptions<ConfiguracaoCadastro> configuracao,
        ILogger<ServicoAcesso> registros,
        CancellationToken cancelamento)
    {
        var versao = configuracao.Value.VersaoTermos;
        if (!confirmacao.Disponivel || string.IsNullOrWhiteSpace(versao))
        {
            return TypedResults.Problem("O cadastro está indisponível.", statusCode: 503);
        }

        if (!requisicao.AceitouTermos || !string.Equals(requisicao.VersaoTermos, versao, StringComparison.Ordinal))
        {
            return TypedResults.BadRequest("Aceite a versão vigente dos termos.");
        }

        if (string.IsNullOrWhiteSpace(requisicao.Nome)
            || !requisicao.Senha.Any(char.IsLetter)
            || !requisicao.Senha.Any(char.IsDigit))
        {
            return TypedResults.BadRequest("Informe o nome e uma senha com letras e números.");
        }

        var usuario = await servico.RegistrarAsync(
            requisicao.Nome,
            requisicao.Email,
            requisicao.Senha,
            versao,
            cancelamento);

        if (usuario is null)
        {
            return TypedResults.Accepted(uri: (string?)null);
        }

        var codigo = confirmacao.CriarCodigo(usuario.Id);
        if (confirmacao.UsarCodigoLocal)
        {
            return TypedResults.Accepted(uri: (string?)null, value: new CodigoConfirmacaoLocal(codigo));
        }

        try
        {
            await confirmacao.EnviarAsync(usuario.Email, codigo, cancelamento);
        }
        catch (SmtpException excecao)
        {
            registros.LogWarning("Falha temporária na entrega de confirmação de e-mail. Status {Status}.",
                excecao.StatusCode);
        }

        return TypedResults.Accepted(uri: (string?)null);
    }

    private static async Task<IResult> EntrarAsync(
        RequisicaoEntrada requisicao,
        ServicoAcesso servico,
        CancellationToken cancelamento)
    {
        var usuario = await servico.AutenticarAsync(requisicao.Email, requisicao.Senha, cancelamento);
        if (usuario is null)
        {
            return TypedResults.Unauthorized();
        }

        var identidade = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Name, usuario.Nome),
                new Claim(ClaimTypes.Email, usuario.Email)
            ],
            BearerTokenDefaults.AuthenticationScheme);
        return Results.SignIn(new ClaimsPrincipal(identidade), authenticationScheme: BearerTokenDefaults.AuthenticationScheme);
    }

    private static async Task<IResult> ConfirmarAsync(
        RequisicaoConfirmacao requisicao,
        ConfirmacaoEmail confirmacao,
        ServicoAcesso servico,
        CancellationToken cancelamento)
    {
        var usuarioId = confirmacao.LerCodigo(requisicao.Codigo);
        if (usuarioId is null || !await servico.ConfirmarAsync(usuarioId.Value, requisicao.Senha, cancelamento))
        {
            return TypedResults.BadRequest("O código é inválido ou expirou.");
        }

        return TypedResults.NoContent();
    }
}

/// <summary>Dados de registro de uma conta e aceite dos termos.</summary>
public sealed record RequisicaoCadastro(
    [Required, StringLength(150)] string Nome,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Senha,
    [Required, StringLength(100)] string VersaoTermos,
    bool AceitouTermos);

/// <summary>Credenciais para obter uma sessão.</summary>
public sealed record RequisicaoEntrada(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128)] string Senha);

/// <summary>Código recebido no e-mail e senha escolhida no cadastro.</summary>
public sealed record RequisicaoConfirmacao(
    [Required, StringLength(2048)] string Codigo,
    [Required, StringLength(128)] string Senha);

internal sealed record CodigoConfirmacaoLocal(string Codigo);

internal sealed record ContaAcessoDto(Guid Id, string Nome, string Email);
