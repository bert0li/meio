namespace Meio.Domain.Entidade;

/// <summary>Tomador de serviços cadastrado pela empresa emissora.</summary>
public sealed class Tomador : IEntidadeDaEmpresa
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

    public required string Cnpj
    {
        get;
        init;
    }

    public required string Nome
    {
        get;
        init;
    }

    public string? CodigoMunicipio
    {
        get;
        init;
    }

    public DateTimeOffset? ArquivadoEm
    {
        get;
        init;
    }
}
