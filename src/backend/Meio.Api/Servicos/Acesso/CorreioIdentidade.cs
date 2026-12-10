using System.Net;
using System.Net.Mail;

namespace Meio.Api.Servicos.Acesso;

internal sealed class CorreioIdentidade(
    IConfiguration configuracao,
    IHostEnvironment ambiente,
    ILogger<CorreioIdentidade> registros)
{
    public async Task EnviarAsync(string destinatario, string assunto, string destino, CancellationToken cancelamento)
    {
        var secao = configuracao.GetSection("Correio");
        using var mensagem = new MailMessage(secao["Remetente"] ?? "meio@desenvolvimento.test",
            destinatario, assunto, $"Abra o endereço para concluir a solicitação do Meio:\n\n{destino}")
        {
            BodyTransferEncoding = System.Net.Mime.TransferEncoding.Base64
        };
        using var cliente = new SmtpClient();
        var diretorioLocal = secao["DiretorioLocal"];
        if (ambiente.IsDevelopment() && string.IsNullOrWhiteSpace(secao["Servidor"]))
        {
            var caminho = Path.GetFullPath(diretorioLocal ?? Path.Combine(Path.GetTempPath(), "meio-correio"));
            var pasta = Directory.CreateDirectory(caminho);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(pasta.FullName,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            cliente.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            cliente.PickupDirectoryLocation = pasta.FullName;
        }
        else
        {
            cliente.Host = secao["Servidor"] ?? throw new InvalidOperationException("Configure Correio:Servidor.");
            cliente.Port = secao.GetValue("Porta", 587);
            cliente.EnableSsl = true;
            if (secao["Usuario"] is { Length: > 0 } usuario)
            {
                cliente.Credentials = new NetworkCredential(usuario, secao["Senha"]);
            }
        }

        try
        {
            await cliente.SendMailAsync(mensagem, cancelamento);
        }
        catch (SmtpException excecao)
        {
            registros.LogWarning("Falha no envio de mensagem de identidade. Código SMTP {Codigo}.", excecao.StatusCode);
        }
    }
}
