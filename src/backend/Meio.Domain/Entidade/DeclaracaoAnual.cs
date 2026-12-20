namespace Meio.Domain.Entidade;

/// <summary>Registro da DASN-SIMEI de uma empresa para um ano de referência.</summary>
public sealed class DeclaracaoAnual : IEntidadeDaEmpresa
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

    public required int AnoReferencia
    {
        get;
        init;
    }

    public required decimal FaturamentoDeclarado
    {
        get;
        init;
    }

    public required bool TeveEmpregado
    {
        get;
        init;
    }

    public DateTimeOffset? ConfirmadaEm
    {
        get;
        init;
    }

    public DateTimeOffset? TransmitidaEm
    {
        get;
        init;
    }

    public Guid? DocumentoReciboId
    {
        get;
        init;
    }
    /// <summary>Entrega feita fora do Meio e registrada com recibo.</summary>
    public bool EntregueForaDoMei
    {
        get;
        set;
    }
}
