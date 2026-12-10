namespace Meio.Domain.Entidade;

/// <summary>Metadados de um arquivo fiscal ou operacional armazenado de forma privada.</summary>
public sealed class Documento : IEntidadeDaEmpresa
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

    public required string NomeArquivo
    {
        get;
        init;
    }

    public required string TipoConteudo
    {
        get;
        init;
    }

    public required string ChaveArmazenamento
    {
        get;
        init;
    }

    public required DateTimeOffset GuardadoEm
    {
        get;
        init;
    }
}
