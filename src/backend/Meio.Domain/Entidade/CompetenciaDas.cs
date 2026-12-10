namespace Meio.Domain.Entidade;

/// <summary>Competência mensal do DAS acompanhada para uma empresa.</summary>
public sealed class CompetenciaDas : IEntidadeDaEmpresa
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

    /// <summary>Primeiro dia do mês de referência.</summary>
    public required DateOnly MesReferencia
    {
        get;
        init;
    }
}
