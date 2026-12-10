namespace Meio.Domain.Entidade;

/// <summary>Valor registrado para compor a apuração de receita da empresa.</summary>
public sealed class LancamentoReceita : IEntidadeDaEmpresa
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

    public Guid? NotaFiscalId
    {
        get;
        init;
    }

    public required OrigemReceita Origem
    {
        get;
        init;
    }

    public required decimal Valor
    {
        get;
        init;
    }

    public required DateOnly InicioPeriodo
    {
        get;
        init;
    }

    public required DateOnly FimPeriodo
    {
        get;
        init;
    }

    public required DateTimeOffset RegistradoEm
    {
        get;
        init;
    }
}

/// <summary>Origem informada para compor o faturamento.</summary>
public enum OrigemReceita
{
    NotaFiscal,
    FaturamentoAnterior,
    ReceitaExterna
}
