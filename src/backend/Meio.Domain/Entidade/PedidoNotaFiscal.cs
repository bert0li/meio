namespace Meio.Domain.Entidade;

/// <summary>Solicitação de emissão com os dados fiscais informados para aquela ocorrência.</summary>
public sealed class PedidoNotaFiscal : IEntidadeDaEmpresa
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

    public required Guid TomadorId
    {
        get;
        init;
    }

    public required Guid ServicoPrestadoId
    {
        get;
        init;
    }

    public Guid? AgendamentoNotaFiscalId
    {
        get;
        init;
    }

    public DateOnly? CompetenciaAgendamento
    {
        get;
        init;
    }

    public required string ChaveIdempotencia
    {
        get;
        init;
    }

    public required string DocumentoTomadorNaEmissao
    {
        get;
        init;
    }

    public required string NomeTomadorNaEmissao
    {
        get;
        init;
    }

    public required string DescricaoServicoNaEmissao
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

    public required decimal Valor
    {
        get;
        init;
    }

    public required DateOnly DataPrestacao
    {
        get;
        set;
    }

    public bool Simulada
    {
        get; set;
    }

    public bool DataPrestacaoCorrigida
    {
        get; set;
    }

    public bool EnvioSimuladoConfirmado
    {
        get; set;
    }

    public required SituacaoPedidoNotaFiscal Situacao
    {
        get;
        set;
    }

    public required DateTimeOffset SolicitadoEm
    {
        get;
        init;
    }

    public string? IdentificadorDps
    {
        get;
        init;
    }
    /// <summary>Motivo da rejeição devolvido pelo emissor.</summary>
    public string? MotivoRejeicao
    {
        get;
        set;
    }
}

/// <summary>Estados do pedido de emissão de NFS-e.</summary>
public enum SituacaoPedidoNotaFiscal
{
    Rascunho,
    NaFila,
    ResultadoIncerto,
    Autorizado,
    Rejeitado,
    EnvioCancelado,
    RevisarPrestacao,
    AguardandoAutorizacao,
    Cancelado
}
