namespace Meio.Domain.Entidade;

/// <summary>Aviso gerado para uma empresa.</summary>
public sealed class Aviso : IEntidadeDaEmpresa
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

    public required string Codigo
    {
        get;
        init;
    }

    public required string Mensagem
    {
        get;
        init;
    }

    public required DateTimeOffset GeradoEm
    {
        get;
        init;
    }

    public DateTimeOffset? LidoEm
    {
        get;
        init;
    }

    public DateTimeOffset? ResolvidoEm
    {
        get;
        init;
    }
}
