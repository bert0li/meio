namespace Meio.Domain.Entidade;

/// <summary>Resultado autorizado da emissão oficial ou simulada.</summary>
public sealed class NotaFiscal : IEntidadeDaEmpresa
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

    public required Guid PedidoNotaFiscalId
    {
        get;
        init;
    }

    public required string Numero
    {
        get;
        init;
    }

    public required string ChaveAcesso
    {
        get;
        init;
    }

    public required DateTimeOffset AutorizadaEm
    {
        get;
        init;
    }

    public bool Simulada
    {
        get; init;
    }

    public Guid? DocumentoXmlId
    {
        get;
        init;
    }

    public Guid? DocumentoPdfId
    {
        get;
        init;
    }

    /// <summary>Data do cancelamento confirmado. A nota fica no histórico com a situação Cancelada.</summary>
    public DateTimeOffset? CanceladaEm
    {
        get;
        set;
    }

    public string? MotivoCancelamento
    {
        get;
        set;
    }

    public Guid? CanceladaPorUsuarioId
    {
        get;
        set;
    }
}
