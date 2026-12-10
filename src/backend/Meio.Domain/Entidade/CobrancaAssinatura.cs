using Meio.Domain.Regras;

namespace Meio.Domain.Entidade;

/// <summary>Cobrança de mensalidade vinculada à assinatura do Meio.</summary>
public sealed class CobrancaAssinatura : IEntidadeDaEmpresa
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

    public required Guid AssinaturaId
    {
        get;
        init;
    }

    public required string ReferenciaProvedor
    {
        get;
        init;
    }

    public required decimal Valor
    {
        get;
        init;
    }

    public required DateOnly Vencimento
    {
        get;
        init;
    }

    public required SituacaoPagamentoAssinatura SituacaoPagamento
    {
        get;
        init;
    }

    public DateTimeOffset? PagamentoConfirmadoEm
    {
        get;
        init;
    }
}
