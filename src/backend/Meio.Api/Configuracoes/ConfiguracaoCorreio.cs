using System.Net;
using System.Net.Mail;

namespace Meio.Api.Configuracoes;

internal sealed class ConfiguracaoCorreio
{
    public string Servidor { get; init; } = "";
    public int Porta { get; init; } = 587;
    public string Remetente { get; init; } = "";
    public string? Usuario
    {
        get; init;
    }
    public string? Senha
    {
        get; init;
    }
    public bool UsarStartTls { get; init; } = true;
    public bool UsarCaixaLocal
    {
        get; init;
    }
    public string? DiretorioLocal
    {
        get; init;
    }

    public bool SmtpLocal =>
        !UsarCaixaLocal
        && !UsarStartTls
        && IPAddress.TryParse(Servidor, out var endereco)
        && IPAddress.IsLoopback(endereco);

    public bool Valida(bool desenvolvimento)
    {
        if (UsarCaixaLocal)
        {
            return desenvolvimento;
        }

        var possuiUsuario = !string.IsNullOrWhiteSpace(Usuario);
        var possuiSenha = !string.IsNullOrWhiteSpace(Senha);
        return Uri.CheckHostName(Servidor) != UriHostNameType.Unknown
            && Porta is >= 1 and <= 65535
            && MailAddress.TryCreate(Remetente, out _)
            && possuiUsuario == possuiSenha
            && (UsarStartTls || (desenvolvimento && SmtpLocal && !possuiUsuario));
    }
}
