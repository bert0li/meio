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
        init;
    }

    public required string CodigoTributacaoNacional
    {
        get;
        init;
    }

    public required string CodigoMunicipio
    {
        get;
        init;
    }

    public decimal? ValorPadrao
    {
        get;
        init;
    }

    public DateTimeOffset? ArquivadoEm
    {
        get;
        init;
    }
}
