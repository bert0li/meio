namespace Meio.Domain.Entidade;

/// <summary>Concessão de acesso gratuito vinculada a uma empresa.</summary>
public sealed class Convite : IEntidadeDaEmpresa
{
    public required Guid Id
    {
        get;
        init;
    }

    public required Guid EmpresaId
    {
        get;
        init;
    }

    public required Guid EmitidoPorUsuarioId
    {
        get;
        init;
    }

    public required DateTimeOffset EmitidoEm
    {
        get;
        init;
    }

    public DateTimeOffset? AceitoEm
    {
        get;
        private set;
    }

    public DateTimeOffset? ExpiraEm
    {
        get;
        init;
    }

    public DateTimeOffset? RevogadoEm
    {
        get;
        init;
    }

    public bool PodeAceitar(DateTimeOffset agora)
    {
        return RevogadoEm is null && (ExpiraEm is null || ExpiraEm > agora);
    }

    public void Aceitar(DateTimeOffset agora)
    {
        AceitoEm ??= agora;
    }
}
