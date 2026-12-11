using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Repositorios;

internal sealed class RepositorioDasSimulado(ContextoBancoMeio banco) : IRepositorioDasSimulado
{
    public async Task<IReadOnlyList<EventoDasSimulado>> ListarEventosAsync(
        Guid empresaId,
        DateOnly inicio,
        DateOnly fim,
        CancellationToken cancelamento)
    {
        return await banco.Set<EventoDasSimulado>()
            .AsNoTracking()
            .Where(evento => evento.EmpresaId == empresaId
                && evento.MesReferencia >= inicio && evento.MesReferencia < fim)
            .OrderBy(evento => evento.MesReferencia)
            .ThenBy(evento => evento.Revisao)
            .ToListAsync(cancelamento);
    }

    public void Adicionar(EventoDasSimulado evento)
    {
        banco.Add(evento);
    }
}
