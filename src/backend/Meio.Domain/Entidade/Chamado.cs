namespace Meio.Domain.Entidade;

/// <summary>Atendimento do titular vinculado a uma empresa.</summary>
public sealed class Chamado : IEntidadeDaEmpresa
{
    public required Guid Id
    {
        get; init;
    }
    public required Guid EmpresaId
    {
        get; init;
    }
    public required Guid AbertoPorId
    {
        get; init;
    }
    public required string Assunto
    {
        get; init;
    }
    public required DateTimeOffset AbertoEm
    {
        get; init;
    }
    public Guid? ResponsavelId
    {
        get; set;
    }
    public SituacaoChamado Situacao
    {
        get; set;
    }
}

/// <summary>Estado do atendimento.</summary>
public enum SituacaoChamado
{
    Aberto,
    EmAtendimento,
    AguardandoCliente,
    Resolvido
}
