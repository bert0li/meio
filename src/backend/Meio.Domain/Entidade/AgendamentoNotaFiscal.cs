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
        set;
    }

    public required Guid ServicoPrestadoId
    {
        get;
        set;
    }

    public required Guid AutorizadoPorUsuarioId
    {
        get;
        set;
    }

    public required DateTimeOffset AutorizadoEm
    {
        get;
        set;
    }

    public required decimal Valor
    {
        get;
        set;
    }

    /// <summary>Dia fixo de 1 a 28. Nulo indica o último dia do mês.</summary>
    public int? DiaDoMes
    {
        get;
        set;
    }

    public DateTimeOffset? PausadoEm
    {
        get;
        private set;
    }

    public ProgramacaoPrestacao? RegraPrestacao
    {
        get; set;
    }

    public int? DiaPrestacao
    {
        get; set;
    }

    public DateOnly? InicioSimulacao
    {
        get; set;
    }

    public string? DadosFiscaisSimulacao
    {
        get; set;
    }

    public bool ReautorizacaoPendente
    {
        get; set;
    }

    public Guid Revisao
    {
        get; private set;
    }

    public void AtualizarRevisao()
    {
        Revisao = Guid.NewGuid();
    }

    public void AlterarPausa(bool pausar, DateTimeOffset agora)
    {
        PausadoEm = pausar ? PausadoEm ?? agora : null;
        AtualizarRevisao();
    }
}

/// <summary>Regra da data da prestação configurada pelo titular para o teste da recorrência.</summary>
public enum ProgramacaoPrestacao
{
    DiaDoEnvio,
    DiaFixo,
    UltimoDia
}
