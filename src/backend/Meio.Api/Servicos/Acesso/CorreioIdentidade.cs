using System.Net;
using System.Net.Mail;
using Meio.Api.Configuracoes;
using Microsoft.Extensions.Options;

namespace Meio.Api.Servicos.Acesso;

internal sealed class CorreioIdentidade(
    IOptions<ConfiguracaoCorreio> opcoes,
    ILogger<CorreioIdentidade> registros) : ICorreioIdentidade
{
    private readonly ConfiguracaoCorreio configuracao = opcoes.Value;

    public bool UsaCaixaLocal => configuracao.UsarCaixaLocal;
    public bool UsaSmtpLocal => configuracao.SmtpLocal;

    public async Task EnviarAsync(string destinatario, string assunto, string destino, CancellationToken cancelamento)
    {
        var remetente = UsaCaixaLocal && string.IsNullOrWhiteSpace(configuracao.Remetente)
            ? "meio@desenvolvimento.test"
            : configuracao.Remetente;
        using var mensagem = new MailMessage(remetente,
            destinatario, assunto, $"Abra o endereço para concluir a solicitação do Meio:\n\n{destino}")
        {
            BodyTransferEncoding = System.Net.Mime.TransferEncoding.Base64
        };
        using var cliente = new SmtpClient();
        var diretorioLocal = configuracao.DiretorioLocal;
        if (UsaCaixaLocal)
        {
            var caminho = string.IsNullOrWhiteSpace(diretorioLocal)
                ? Path.Combine(Path.GetTempPath(), "meio-correio")
                : Path.GetFullPath(diretorioLocal);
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
            cliente.Host = configuracao.Servidor;
            cliente.Port = configuracao.Porta;
            cliente.EnableSsl = configuracao.UsarStartTls;
            if (!string.IsNullOrWhiteSpace(configuracao.Usuario))
            {
                cliente.Credentials = new NetworkCredential(configuracao.Usuario, configuracao.Senha);
            }
        }

        try
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
            limite.CancelAfter(TimeSpan.FromSeconds(15));
            await cliente.SendMailAsync(mensagem, limite.Token);
        }
        catch (OperationCanceledException) when (!cancelamento.IsCancellationRequested)
        {
            registros.LogWarning("O envio da mensagem de identidade excedeu o tempo limite.");
        }
        catch (SmtpException excecao)
        {
            registros.LogWarning("Falha no envio de mensagem de identidade. Código SMTP {Codigo}.", excecao.StatusCode);
        }
    }
}

internal interface ICorreioIdentidade
{
    bool UsaCaixaLocal
    {
        get;
    }

    bool UsaSmtpLocal
    {
        get;
    }

    Task EnviarAsync(string destinatario, string assunto, string destino, CancellationToken cancelamento);
}
