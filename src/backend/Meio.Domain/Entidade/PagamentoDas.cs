namespace Meio.Domain.Entidade;

/// <summary>Evidência oficial de pagamento do DAS vinculada à competência.</summary>
public sealed class PagamentoDas : IEntidadeDaEmpresa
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

    public required Guid CompetenciaDasId
    {
        get;
        init;
    }

    public Guid? GuiaDasId
    {
        get;
        init;
    }

    public required string IdentificadorOficial
    {
        get;
        init;
    }

    public required decimal ValorPago
    {
        get;
        init;
    }

    public required DateOnly DataPagamento
    {
        get;
        init;
    }

    public required DateTimeOffset ConfirmadoEm
    {
        get;
        init;
    }
}
