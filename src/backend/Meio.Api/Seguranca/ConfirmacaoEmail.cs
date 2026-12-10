using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Meio.Api.Seguranca;

internal sealed class ConfiguracaoCadastro
{
    public string? VersaoTermos
    {
        get; init;
    }
    public string? EnderecoPublico
    {
        get; init;
    }
    public string? ServidorSmtp
    {
        get; init;
    }
    public int PortaSmtp { get; init; } = 587;
    public string? Remetente
    {
        get; init;
    }
    public string? UsuarioSmtp
    {
        get; init;
    }
    public string? SenhaSmtp
    {
        get; init;
    }
    public bool RetornarCodigoEmDesenvolvimento
    {
        get; init;
    }
}

internal sealed class ConfirmacaoEmail(
    IDataProtectionProvider protecao,
    IOptions<ConfiguracaoCadastro> configuracao,
    IWebHostEnvironment ambiente)
{
    private readonly ITimeLimitedDataProtector _protetor = protecao
        .CreateProtector("Meio.Cadastro.ConfirmacaoEmail")
        .ToTimeLimitedDataProtector();

    public bool UsarCodigoLocal =>
        ambiente.IsDevelopment() && configuracao.Value.RetornarCodigoEmDesenvolvimento;

    public bool Disponivel =>
        UsarCodigoLocal ||
        (!string.IsNullOrWhiteSpace(configuracao.Value.ServidorSmtp)
         && MailAddress.TryCreate(configuracao.Value.Remetente, out _)
         && Uri.TryCreate(configuracao.Value.EnderecoPublico, UriKind.Absolute, out var endereco)
         && endereco.Scheme == Uri.UriSchemeHttps);

    public string CriarCodigo(Guid usuarioId)
    {
        return _protetor.Protect(usuarioId.ToString("N"), TimeSpan.FromMinutes(30));
    }

    public Guid? LerCodigo(string codigo)
    {
        try
        {
            return Guid.TryParseExact(_protetor.Unprotect(codigo), "N", out var id) ? id : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    public async Task EnviarAsync(string email, string codigo, CancellationToken cancelamento)
    {
        var opcoes = configuracao.Value;
        using var cliente = new SmtpClient(opcoes.ServidorSmtp!, opcoes.PortaSmtp)
        {
            EnableSsl = true
        };

        if (!string.IsNullOrWhiteSpace(opcoes.UsuarioSmtp))
        {
            cliente.Credentials = new NetworkCredential(opcoes.UsuarioSmtp, opcoes.SenhaSmtp);
        }

        var endereco = new Uri(new Uri(opcoes.EnderecoPublico!, UriKind.Absolute), "/confirmar-email");
        using var mensagem = new MailMessage(opcoes.Remetente!, email)
        {
            Subject = "Confirme seu e-mail no Meio",
            Body = $"Confirme seu cadastro no Meio em {endereco} usando o código:\n\n{codigo}"
        };

        await cliente.SendMailAsync(mensagem, cancelamento);
    }
}
