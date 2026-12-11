using Meio.Domain.Entidade;

namespace Meio.Application.Interfaces.Persistencia;

/// <summary>Consulta o histórico isolado do DAS simulado.</summary>
public interface IRepositorioDasSimulado
{
    Task<IReadOnlyList<EventoDasSimulado>> ListarEventosAsync(
        Guid empresaId,
        DateOnly inicio,
        DateOnly fim,
        CancellationToken cancelamento);

    void Adicionar(EventoDasSimulado evento);
}
