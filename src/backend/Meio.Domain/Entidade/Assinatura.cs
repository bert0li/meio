namespace Meio.Domain.Entidade;

/// <summary>Contratação da mensalidade por uma empresa.</summary>
public sealed class Assinatura : IEntidadeDaEmpresa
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

    public required string ReferenciaProvedor
    {
        get;
        init;
    }

    public required DateTimeOffset CriadaEm
    {
        get;
        init;
    }

    public DateTimeOffset? AtivadaEm
    {
        get;
        init;
    }

    public DateTimeOffset? CanceladaEm
    {
        get;
        init;
    }
}
