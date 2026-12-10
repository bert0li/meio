using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Threading.RateLimiting;
using Meio.Api.Configuracoes;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Meio.Infrastructure.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Meio.Api.Servicos.Acesso;

internal sealed class ServicoContas(
    ContextoBancoMeio banco,
    UserManager<ContaIdentidade> contas,
    ConfiguracaoIdentidade configuracao,
    CorreioIdentidade correio,
    PartitionedRateLimiter<Guid> limiteReenvio,
    TimeProvider relogio)
{
    public static bool EmailValido(string email)
    {
        return email.Length is > 0 and <= 254 && new EmailAddressAttribute().IsValid(email);
    }

    public async Task<bool> CadastrarAsync(
        string nome, string email, string senha, CancellationToken cancelamento)
    {
        if (!EmailValido(email) || nome.Length is < 1 or > 150 || senha.Length is < 12 or > 128)
        {
            return false;
        }

        var id = Guid.NewGuid();
        var conta = new ContaIdentidade
        {
            Id = id,
            Email = email,
            UserName = email,
            LockoutEnabled = true,
            Perfil = new Usuario
            {
                Id = id,
                Nome = nome,
                Email = email,
                CriadoEm = relogio.GetUtcNow(),
                EmissorIdentidade = configuracao.Emissor,
                SujeitoIdentidade = id.ToString()
            }
        };
        foreach (var validador in contas.PasswordValidators)
        {
            if (!(await validador.ValidateAsync(contas, conta, senha)).Succeeded)
            {
                return false;
            }
        }

        if (await contas.FindByEmailAsync(email) is not null)
        {
            return true;
        }

        cancelamento.ThrowIfCancellationRequested();
        try
        {
            // O armazenamento do Identity persiste a conta e o perfil relacionado no mesmo salvamento.
            var resultado = await contas.CreateAsync(conta, senha);
            if (!resultado.Succeeded)
            {
                return resultado.Errors.Any(erro => erro.Code is "DuplicateEmail" or "DuplicateUserName");
            }
        }
        catch (DbUpdateException excecao) when (excecao.InnerException is MySqlException { Number: 1062 })
        {
            return true;
        }

        await EnviarConfirmacaoAsync(conta, cancelamento);
        return true;
    }

    public async Task SolicitarConfirmacaoAsync(string email, CancellationToken cancelamento)
    {
        if (!EmailValido(email) || await contas.FindByEmailAsync(email) is not { EmailConfirmed: false } conta)
        {
            return;
        }

        if (!await banco.Set<Usuario>().AnyAsync(
                usuario => usuario.Id == conta.Id && usuario.DesativadoEm == null, cancelamento))
        {
            return;
        }

        using var permissao = limiteReenvio.AttemptAcquire(conta.Id);
        if (permissao.IsAcquired)
        {
            await EnviarConfirmacaoAsync(conta, cancelamento);
        }
    }

    public async Task<bool> ConfirmarAsync(Guid id, string codigo, CancellationToken cancelamento)
    {
        var conta = await contas.FindByIdAsync(id.ToString());
        var token = Decodificar(codigo);
        if (conta is null || token is null)
        {
            return false;
        }

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        if (!(await contas.ConfirmEmailAsync(conta, token)).Succeeded)
        {
            return false;
        }

        var usuario = await banco.Set<Usuario>().SingleAsync(item => item.Id == id, cancelamento);
        usuario.ConfirmarEmail(relogio.GetUtcNow());
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return true;
    }

    public async Task SolicitarRecuperacaoAsync(string email, CancellationToken cancelamento)
    {
        if (!EmailValido(email))
        {
            return;
        }

        var conta = await contas.FindByEmailAsync(email);
        if (conta is null || !conta.EmailConfirmed)
        {
            return;
        }

        var codigo = await contas.GeneratePasswordResetTokenAsync(conta);
        await EnviarAsync(conta, codigo, "/identidade/redefinir", "Redefina sua senha do Meio", cancelamento);
    }

    public Task<bool> RedefinirAsync(Guid id, string codigo, string senha, CancellationToken cancelamento)
    {
        var token = Decodificar(codigo);
        return token is not null && senha.Length is >= 12 and <= 128
            ? AtualizarSenhaAsync(id, conta => contas.ResetPasswordAsync(conta, token, senha),
                "redefinir_senha", cancelamento)
            : Task.FromResult(false);
    }

    public Task<bool> AlterarSenhaAsync(
        Guid id, string senhaAtual, string novaSenha, CancellationToken cancelamento)
    {
        return AtualizarSenhaAsync(id, conta => contas.ChangePasswordAsync(conta, senhaAtual, novaSenha),
            "alterar_senha", cancelamento);
    }

    private async Task<bool> AtualizarSenhaAsync(
        Guid id, Func<ContaIdentidade, Task<IdentityResult>> atualizar, string acao, CancellationToken cancelamento)
    {
        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var usuarios = await banco.Set<Usuario>().FromSqlInterpolated(
            $"SELECT * FROM usuarios WHERE Id = {id} FOR UPDATE").ToListAsync(cancelamento);
        var usuario = usuarios.SingleOrDefault();
        if (usuario is not { DesativadoEm: null }
            || await contas.FindByIdAsync(id.ToString()) is not { } conta
            || !(await atualizar(conta)).Succeeded)
        {
            return false;
        }

        var agora = relogio.GetUtcNow();
        usuario.RegistrarSaida(agora);
        await banco.Set<SessaoAcesso>().Where(item => item.UsuarioId == id && item.RevogadaEm == null)
            .ExecuteUpdateAsync(atualizacao => atualizacao
                .SetProperty(item => item.RevogadaEm, agora)
                .SetProperty(item => item.CredencialProtegida, ""), cancelamento);
        banco.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = id,
            RegistroId = id,
            TipoRegistro = "acesso",
            Acao = acao,
            Resultado = "concluido",
            OcorridoEm = agora
        });
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return true;
    }

    private async Task EnviarConfirmacaoAsync(ContaIdentidade conta, CancellationToken cancelamento)
    {
        var codigo = await contas.GenerateEmailConfirmationTokenAsync(conta);
        await EnviarAsync(conta, codigo, "/identidade/confirmar", "Confirme seu e-mail no Meio", cancelamento);
    }

    private Task EnviarAsync(
        ContaIdentidade conta, string codigo, string rota, string assunto, CancellationToken cancelamento)
    {
        var destino = QueryHelpers.AddQueryString(configuracao.OrigemPublica + rota, new Dictionary<string, string?>
        {
            ["id"] = conta.Id.ToString(),
            ["codigo"] = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(codigo))
        });
        return correio.EnviarAsync(conta.Email!, assunto, destino, cancelamento);
    }

    private static string? Decodificar(string codigo)
    {
        if (codigo.Length is < 1 or > 2048)
        {
            return null;
        }

        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(codigo));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
