namespace Meio.Domain.Entidade;

/// <summary>Histórico de teste de uma competência, separado dos registros fiscais oficiais.</summary>
public sealed class EventoDasSimulado : IEntidadeDaEmpresa
{
    public required Guid Id
    {
        get; init;
    }

    public required Guid EmpresaId
    {
        get; init;
    }

    public required DateOnly MesReferencia
    {
        get; init;
    }

    public required int Revisao
    {
        get; init;
    }

    public required TipoEventoDasSimulado Tipo
    {
        get; init;
    }

    /// <summary>Autor da ação manual. A rotina mensal não tem usuário associado.</summary>
    public required Guid? UsuarioId
    {
        get; init;
    }

    public required DateTimeOffset OcorridoEm
    {
        get; init;
    }

    public Guid? GuiaId
    {
        get; init;
    }

    public DateOnly? Vencimento
    {
        get; init;
    }

    public DateOnly? LimiteAcolhimento
    {
        get; init;
    }

    public decimal? Valor
    {
        get; init;
    }

    /// <summary>Data de arrecadação informada pelo retorno simulado do PAGTOWEB.</summary>
    public DateOnly? DataPagamento
    {
        get; init;
    }
}

/// <summary>Ações distintas para emissão, simulação bancária e consulta de pagamento.</summary>
public enum TipoEventoDasSimulado
{
    GuiaEmitida,
    PagamentoNoBanco,
    PagamentoNaoLocalizado,
    PagamentoConfirmado
}
