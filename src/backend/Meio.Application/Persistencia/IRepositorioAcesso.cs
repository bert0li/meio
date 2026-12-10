using Meio.Domain.Entidade;

namespace Meio.Application.Persistencia;

public sealed record IdentidadeExterna(string Emissor, string Sujeito, string Nome, string Email);

public interface IRepositorioAcesso
{
    Task<Guid?> AbrirAsync(
        IdentidadeExterna identidade,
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

    Task<IReadOnlyList<SessaoAcesso>> BuscarCredenciaisRevogadasAsync(
        DateTimeOffset agora, DateTimeOffset inatividade, CancellationToken cancelamento);

    Task LimparCredencialAsync(Guid id, CancellationToken cancelamento);
}
