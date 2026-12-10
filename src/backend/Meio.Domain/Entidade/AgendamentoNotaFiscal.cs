namespace Meio.Domain.Entidade;

/// <summary>Autorização do cliente para solicitar uma nota mensal.</summary>
public sealed class AgendamentoNotaFiscal : IEntidadeDaEmpresa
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

    public required Guid AutorizadoPorUsuarioId
    {
        get;
        init;
    }

    public required DateTimeOffset AutorizadoEm
    {
        get;
        init;
    }

    public required decimal Valor
    {
        get;
        init;
    }

    /// <summary>Dia fixo de 1 a 28. Nulo indica o último dia do mês.</summary>
    public int? DiaDoMes
    {
        get;
        init;
    }

    public DateTimeOffset? PausadoEm
    {
        get;
        private set;
    }

    public void AlterarPausa(bool pausar, DateTimeOffset agora)
    {
        PausadoEm = pausar ? PausadoEm ?? agora : null;
    }
}
