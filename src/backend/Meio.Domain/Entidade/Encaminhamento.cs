namespace Meio.Domain.Entidade;

/// <summary>Encaminhamento de um caso para atendimento contábil.</summary>
public sealed class Encaminhamento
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

    public Guid? TriagemId
    {
        get;
        init;
    }

    public required Guid UsuarioId
    {
        get;
        init;
    }

    public required string Motivo
    {
        get;
        init;
    }

    public required DateTimeOffset RegistradoEm
    {
        get;
        init;
    }

    public DateTimeOffset? AutorizadoPeloClienteEm
    {
        get;
        init;
    }
}
