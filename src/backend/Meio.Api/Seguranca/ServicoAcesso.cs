using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Microsoft.AspNetCore.Identity;

namespace Meio.Api.Seguranca;

internal sealed class ServicoAcesso(
    IRepositorioCadastro cadastro,
    IUnidadeDeTrabalho unidade,
    IPasswordHasher<Usuario> senhas,
    TimeProvider relogio)
{
    public async Task<Usuario?> RegistrarAsync(
        string nome,
        string email,
        string senha,
        string versaoTermos,
        CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = nome.Trim(),
            Email = NormalizarEmail(email),
            CriadoEm = agora,
            VersaoTermos = versaoTermos,
            TermosAceitosEm = agora
        };

        cadastro.AdicionarUsuario(usuario, senhas.HashPassword(usuario, senha));
        return await unidade.SalvarAsync(cancelamento) ? usuario : null;
    }

    public async Task<Usuario?> AutenticarAsync(string email, string senha, CancellationToken cancelamento)
    {
        var credencial = await cadastro.BuscarCredencialAsync(NormalizarEmail(email), cancelamento);
        if (credencial is not { } registro || registro.Usuario.EmailConfirmadoEm is null)
        {
            return null;
        }

        return senhas.VerifyHashedPassword(registro.Usuario, registro.SenhaProtegida, senha)
            == PasswordVerificationResult.Failed ? null : registro.Usuario;
    }

    public async Task<bool> ConfirmarAsync(Guid usuarioId, string senha, CancellationToken cancelamento)
    {
        var usuario = await cadastro.BuscarUsuarioAsync(usuarioId, cancelamento);
        if (usuario is null)
        {
            return false;
        }

        var credencial = await cadastro.BuscarCredencialAsync(usuario.Email, cancelamento);
        if (credencial is not { } registro || registro.Usuario.Id != usuarioId
            || senhas.VerifyHashedPassword(usuario, registro.SenhaProtegida, senha) == PasswordVerificationResult.Failed)
        {
            return false;
        }

        usuario.ConfirmarEmail(relogio.GetUtcNow());
        return await unidade.SalvarAsync(cancelamento);
    }

    private static string NormalizarEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
