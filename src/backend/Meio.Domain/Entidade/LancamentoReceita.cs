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
        set;
    }

    public required DateOnly InicioPeriodo
    {
        get;
        set;
    }

    public required DateOnly FimPeriodo
    {
        get;
        set;
    }

    public required DateTimeOffset RegistradoEm
    {
        get;
        init;
    }

    /// <summary>Descrição informada para receita sem nota ou faturamento anterior.</summary>
    public string? Descricao
    {
        get;
        set;
    }

    /// <summary>Tipo de cliente da receita sem nota.</summary>
    public TipoClienteReceita? TipoCliente
    {
        get;
        set;
    }

    /// <summary>Nota emitida em mês diferente do serviço: o lançamento aguarda revisão da operação.</summary>
    public bool RevisaoPendente
    {
        get;
        set;
    }

    public DateTimeOffset? RevisadoEm
    {
        get;
        set;
    }

    /// <summary>Data de emissão da nota, no horário de Brasília, quando o lançamento vem de nota.</summary>
    public DateOnly? DataEmissaoNota
    {
        get;
        init;
    }

    /// <summary>Preenchido quando a nota de origem é cancelada: o valor deixa de contar no faturamento.</summary>
    public DateTimeOffset? EstornadoEm
    {
        get;
        set;
    }

    public bool PeriodoEmUmAno => InicioPeriodo.Year == FimPeriodo.Year;

    /// <summary>
    /// Registra a nota autorizada no faturamento na data definida por
    /// <see cref="Regras.RegrasFiscais.DefinirCompetenciaReceita"/>: emissão ou prestação, conforme o mês.
    /// </summary>
    public static LancamentoReceita DaNotaAutorizada(
        NotaFiscal nota,
        PedidoNotaFiscal pedido,
        Regras.CompetenciaReceita competencia,
        DateOnly dataEmissao,
        DateTimeOffset registradoEm) => new()
        {
            Id = Guid.NewGuid(),
            EmpresaId = nota.EmpresaId,
            NotaFiscalId = nota.Id,
            Origem = OrigemReceita.NotaFiscal,
            Valor = pedido.Valor,
            InicioPeriodo = competencia.Data,
            FimPeriodo = competencia.Data,
            RegistradoEm = registradoEm,
            DataEmissaoNota = dataEmissao,
            RevisaoPendente = competencia.RequerRevisao
        };
}

/// <summary>Origem informada para compor o faturamento.</summary>
public enum OrigemReceita
{
    NotaFiscal,
    FaturamentoAnterior,
    ReceitaExterna
}

/// <summary>Tipo de cliente informado na receita sem nota.</summary>
public enum TipoClienteReceita
{
    PessoaFisica,
    PessoaJuridica
}
