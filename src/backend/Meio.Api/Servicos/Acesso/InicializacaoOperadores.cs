using Meio.Api.Configuracoes;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Acesso;

internal static class InicializacaoOperadores
{
    public static async Task ExecutarAsync(WebApplication aplicacao)
    {
        var desenvolvimento = aplicacao.Environment.IsDevelopment();
        if (!desenvolvimento && !aplicacao.Environment.IsProduction())
        {
            return;
        }

        var configuracao = aplicacao.Configuration.GetSection(ConfiguracaoOperadoresIniciais.Secao)
            .Get<ConfiguracaoOperadoresIniciais>();
        if (configuracao is not { Habilitado: true })
        {
            return;
        }

        Validar(configuracao, desenvolvimento);
        if (string.IsNullOrWhiteSpace(aplicacao.Configuration.GetConnectionString("DefaultConnection")))
        {
            throw new InvalidOperationException("Configure o banco antes de criar o administrador inicial.");
        }

        var cancelamento = aplicacao.Lifetime.ApplicationStopping;
        await using (var escopo = aplicacao.Services.CreateAsyncScope())
        {
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
            if ((await banco.Database.GetPendingMigrationsAsync(cancelamento)).Any())
            {
                throw new InvalidOperationException("Aplique as migrações antes de criar o administrador inicial.");
            }
        }

        var senha = desenvolvimento ? configuracao.SenhaDesenvolvimento : null;
        var dados = configuracao.Administrador;
        await using var escopoCriacao = aplicacao.Services.CreateAsyncScope();
        var contas = escopoCriacao.ServiceProvider.GetRequiredService<ServicoContas>();
        var resultado = await contas.CriarAdministradorInicialAsync(
            dados.Nome.Trim(), dados.Email.Trim(), senha, cancelamento);
        switch (resultado)
        {
            case ResultadoContaOperador.Criado:
                aplicacao.Logger.LogInformation("Conta do administrador inicial criada.");
                break;
            case ResultadoContaOperador.Conflito:
                aplicacao.Logger.LogWarning(
                    "O e-mail configurado para o administrador inicial já está em uso. A conta foi preservada.");
                break;
            case ResultadoContaOperador.Invalido:
                throw new InvalidOperationException("Confira os dados e a política de senha do administrador inicial.");
        }
    }

    private static void Validar(ConfiguracaoOperadoresIniciais configuracao, bool desenvolvimento)
    {
        var administrador = configuracao.Administrador;
        if (administrador.Nome.Trim().Length is < 1 or > 150 || !ServicoContas.EmailValido(administrador.Email.Trim()))
        {
            throw new InvalidOperationException("Configure o nome e um e-mail novo para o administrador inicial.");
        }

        if (desenvolvimento && configuracao.SenhaDesenvolvimento is not { Length: >= 12 and <= 128 })
        {
            throw new InvalidOperationException("Configure a senha inicial do administrador nos segredos de desenvolvimento.");
        }
    }
}
