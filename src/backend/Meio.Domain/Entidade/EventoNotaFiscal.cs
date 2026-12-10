namespace Meio.Domain.Entidade;

/// <summary>Ocorrência registrada no histórico de uma nota fiscal autorizada.</summary>
public sealed class EventoNotaFiscal : IEntidadeDaEmpresa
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

    public required Guid NotaFiscalId
    {
        get;
        init;
    }

    public required TipoEventoNotaFiscal Tipo
    {
        get;
        init;
    }

    public DateTimeOffset? RegistradoNoEmissorEm
    {
        get;
        init;
    }

    public required DateTimeOffset RegistradoEm
    {
        get;
        init;
    }

    public string? ProtocoloOficial
    {
        get;
        init;
    }

    public string? Motivo
    {
        get;
        init;
    }
}

/// <summary>Tipos de evento no histórico de uma NFS-e.</summary>
public enum TipoEventoNotaFiscal
{
    Autorizacao,
    Cancelamento,
    Substituicao
}
