namespace Meio.Domain.Entidade;

/// <summary>Serviço cadastrado para uso nas solicitações de NFS-e.</summary>
public sealed class ServicoPrestado : IEntidadeDaEmpresa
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

    public required string Nome
    {
        get;
        set;
    }

    public required string CodigoTributacaoNacional
    {
        get;
        set;
    }

    public required string CodigoMunicipio
    {
        get;
        set;
    }

    public string? Descricao
    {
        get; set;
    }

    public decimal? ValorPadrao
    {
        get;
        set;
    }

    public DateTimeOffset? ArquivadoEm
    {
        get;
        init;
    }
}
