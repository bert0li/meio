namespace Meio.Domain.Entidade;

/// <summary>Versão de uma guia oficial emitida para uma competência do DAS.</summary>
public sealed class GuiaDas : IEntidadeDaEmpresa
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

    public required Guid CompetenciaDasId
    {
        get;
        init;
    }

    public required Guid DocumentoId
    {
        get;
        init;
    }

    public required string IdentificadorOficial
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

    public string? LinhaDigitavel
    {
        get;
        init;
    }

    public required DateTimeOffset ObtidaEm
    {
        get;
        init;
    }
}
