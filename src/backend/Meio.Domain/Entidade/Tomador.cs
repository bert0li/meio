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
        set;
    }

    public string? CodigoMunicipio
    {
        get;
        set;
    }

    public string? Email
    {
        get; set;
    }
    public string? Telefone
    {
        get; set;
    }
    public string? Endereco
    {
        get; set;
    }
    public string? Observacao
    {
        get; set;
    }

    public DateTimeOffset? ArquivadoEm
    {
        get;
        init;
    }
}
