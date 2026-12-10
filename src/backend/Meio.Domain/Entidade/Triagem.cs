using Meio.Domain.Regras;

namespace Meio.Domain.Entidade;

/// <summary>Avaliação inicial registrada durante o cadastro de um cliente.</summary>
public sealed class Triagem
{
    public required Guid Id
    {
        get;
        init;
    }

    public required Guid UsuarioId
    {
        get;
        init;
    }

    public Guid? EmpresaId
    {
        get;
        init;
    }

    public required string RevisaoRegras
    {
        get;
        init;
    }

    public required DadosEmpresa DadosAvaliados
    {
        get;
        init;
    }

    public required IReadOnlyList<PendenciaElegibilidade> Pendencias
    {
        get;
        init;
    }

    public required DateTimeOffset AvaliadaEm
    {
        get;
        init;
    }
}
