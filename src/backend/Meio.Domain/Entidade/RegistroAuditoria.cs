namespace Meio.Domain.Entidade;

/// <summary>Registro de uma ação relevante para a rastreabilidade do negócio.</summary>
public sealed class RegistroAuditoria
{
    public required Guid Id
    {
        get;
        init;
    }

    public Guid? EmpresaId
    {
        get;
        init;
    }

    public Guid? UsuarioId
    {
        get;
        init;
    }

    public required string Acao
    {
        get;
        init;
    }

    public required string TipoRegistro
    {
        get;
        init;
    }

    public Guid? RegistroId
    {
        get;
        init;
    }

    public required string Resultado
    {
        get;
        init;
    }

    public string? Motivo
    {
        get;
        init;
    }

    public required DateTimeOffset OcorridoEm
    {
        get;
        init;
    }

    public string? Correlacao
    {
        get;
        init;
    }
}
