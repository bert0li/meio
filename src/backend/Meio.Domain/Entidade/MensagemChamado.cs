namespace Meio.Domain.Entidade;

/// <summary>Mensagem da conversa de atendimento.</summary>
public sealed class MensagemChamado : IEntidadeDaEmpresa
{
    public required Guid Id
    {
        get; init;
    }
    public required Guid EmpresaId
    {
        get; init;
    }
    public required Guid ChamadoId
    {
        get; init;
    }
    public required Guid AutorId
    {
        get; init;
    }
    public required string Texto
    {
        get; init;
    }
    public required DateTimeOffset EnviadaEm
    {
        get; init;
    }
    public required bool DaEquipe
    {
        get; init;
    }
}
