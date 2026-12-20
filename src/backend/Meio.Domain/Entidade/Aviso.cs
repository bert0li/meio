namespace Meio.Domain.Entidade;

/// <summary>Aviso gerado para uma empresa.</summary>
public sealed class Aviso : IEntidadeDaEmpresa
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

    public required string Codigo
    {
        get;
        init;
    }

    public required string Mensagem
    {
        get;
        init;
    }

    public required DateTimeOffset GeradoEm
    {
        get;
        init;
    }

    public DateTimeOffset? LidoEm
    {
        get;
        init;
    }

    public DateTimeOffset? ResolvidoEm
    {
        get;
        set;
    }

    /// <summary>Gravidade exibida ao titular e à operação.</summary>
    public GravidadeAviso Gravidade
    {
        get;
        init;
    }

    /// <summary>Área do painel que resolve o aviso.</summary>
    public string? Atalho
    {
        get;
        init;
    }

    /// <summary>Identifica a ocorrência (ano, competência, nota) para não repetir o aviso e encerrá-lo sozinho.</summary>
    public string? Referencia
    {
        get;
        init;
    }
}

/// <summary>Gravidade do aviso.</summary>
public enum GravidadeAviso
{
    Informativo,
    Atencao,
    Critico
}
