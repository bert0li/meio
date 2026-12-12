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

    /// <summary>
    /// Registra a nota autorizada no faturamento pela data da prestação do serviço, critério de competência
    /// aprovado para o limite do MEI.
    /// </summary>
    public static LancamentoReceita DaNotaAutorizada(
        NotaFiscal nota,
        PedidoNotaFiscal pedido,
        DateTimeOffset registradoEm) => new()
        {
            Id = Guid.NewGuid(),
            EmpresaId = nota.EmpresaId,
            NotaFiscalId = nota.Id,
            Origem = OrigemReceita.NotaFiscal,
            Valor = pedido.Valor,
            InicioPeriodo = pedido.DataPrestacao,
            FimPeriodo = pedido.DataPrestacao,
            RegistradoEm = registradoEm
        };
}

/// <summary>Origem informada para compor o faturamento.</summary>
public enum OrigemReceita
{
    NotaFiscal,
    FaturamentoAnterior,
    ReceitaExterna
}
