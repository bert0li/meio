using Meio.Domain.Entidade;

namespace Meio.Application.Interfaces.Persistencia;

public interface IRepositorioAcesso
{
    Task<Guid?> AbrirAsync(
        Guid usuarioId,
        DateTimeOffset inicioFluxo,
        DateTimeOffset agora,
        Func<Guid, SessaoAcesso> criarSessao,
        CancellationToken cancelamento);

    Task<SessaoAcesso?> BuscarSessaoAsync(Guid id, CancellationToken cancelamento);

    Task<bool> RenovarAsync(
        Guid id,
        Func<SessaoAcesso, CancellationToken, Task<bool>> renovar,
        CancellationToken cancelamento);

    Task AtualizarAtividadeAsync(Guid id, DateTimeOffset agora, CancellationToken cancelamento);

    Task EncerrarTodasAsync(
        Guid usuarioId, DateTimeOffset agora, string correlacao, CancellationToken cancelamento);

    Task<bool> AceitarTermosAsync(
        Guid usuarioId, string versao, DateTimeOffset agora, string correlacao, CancellationToken cancelamento);
}
