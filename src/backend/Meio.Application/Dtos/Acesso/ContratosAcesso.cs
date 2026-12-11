using System.ComponentModel.DataAnnotations;

namespace Meio.Application.Dtos.Acesso;

/// <summary>E-mail e senha da conta do Meio.</summary>
public sealed record DadosEntrada(
    [Required, MaxLength(254)] string Email,
    [Required, MaxLength(128)] string Senha);

/// <summary>Credencial descartável usada para renovar uma sessão.</summary>
public sealed record DadosRenovacao([Required, StringLength(76, MinimumLength = 76)] string RefreshToken);

/// <summary>Senha atual e nova senha para alteração autenticada.</summary>
public sealed record DadosAlteracaoSenha(
    [Required, MaxLength(128)] string SenhaAtual,
    [Required, StringLength(128, MinimumLength = 12)] string NovaSenha);

/// <summary>Credenciais da sessão e respectivos prazos.</summary>
public sealed record TokensAcessoDto(
    string Token, string RefreshToken, DateTimeOffset TokenExpiraEm, DateTimeOffset SessaoExpiraEm,
    int MinutosInatividade);

/// <summary>Dados da conta autenticada.</summary>
public sealed record ContaAcessoDto(Guid Id, string Nome, string Email, string? VersaoTermos, bool OperadorMei)
{
    /// <summary>Indica se a conta aceitou a versão vigente dos termos.</summary>
    public bool TermosVigentes
    {
        get;
        init;
    }
}
