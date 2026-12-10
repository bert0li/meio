namespace Meio.Domain.Entidade;

/// <summary>Autorização concedida pela empresa para uma finalidade fiscal.</summary>
public sealed class AutorizacaoFiscal : IEntidadeDaEmpresa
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

    public required FinalidadeAutorizacaoFiscal Finalidade
    {
        get;
        init;
    }

    public required string ReferenciaOficial
    {
        get;
        init;
    }

    public required DateTimeOffset ConfirmadaEm
    {
        get;
        init;
    }

    public DateOnly? ValidaAte
    {
        get;
        init;
    }

    public DateTimeOffset? RevogadaEm
    {
        get;
        init;
    }
}

/// <summary>Finalidade da autorização concedida pelo MEI.</summary>
public enum FinalidadeAutorizacaoFiscal
{
    EmissaoNotaFiscal,
    ConsultaPagamentoDas
}
