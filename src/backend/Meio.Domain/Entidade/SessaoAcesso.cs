namespace Meio.Domain.Entidade;

/// <summary>Sessão do Meio e suas credenciais protegidas no servidor.</summary>
public sealed class SessaoAcesso
{
    public required Guid Id
    {
        get;
        init;
    }

    public required Guid UsuarioId
    {
        get;
        init;
    }

    public required DateTimeOffset ExpiraEm
    {
        get;
        init;
    }

    public required DateTimeOffset UltimaAtividadeEm
    {
        get;
        set;
    }

    public DateTimeOffset? RevogadaEm
    {
        get;
        set;
    }

    public required string CredencialProtegida
    {
        get;
        set;
    }

    public required DateTimeOffset TokenExpiraEm
    {
        get;
        set;
    }
}
