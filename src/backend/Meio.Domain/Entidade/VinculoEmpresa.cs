namespace Meio.Domain.Entidade;

/// <summary>Vínculo entre uma conta e a empresa que ela pode operar.</summary>
public sealed class VinculoEmpresa : IEntidadeDaEmpresa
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

    public required Guid UsuarioId
    {
        get;
        init;
    }

    public required DateTimeOffset VinculadoEm
    {
        get;
        init;
    }

    public DateTimeOffset? RevogadoEm
    {
        get;
        init;
    }
}
