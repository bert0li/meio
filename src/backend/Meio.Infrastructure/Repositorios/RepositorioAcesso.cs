using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Repositorios;

public sealed class RepositorioAcesso(ContextoBancoMeio contexto) : IRepositorioAcesso
{
    public async Task<Guid?> AbrirAsync(
        Guid usuarioId,
        DateTimeOffset inicioFluxo,
        DateTimeOffset agora,
        Func<Guid, SessaoAcesso> criarSessao,
        CancellationToken cancelamento)
    {
        await using var transacao = await contexto.Database.BeginTransactionAsync(cancelamento);
        var usuario = await BloquearUsuarioAsync(usuarioId, cancelamento);
        if (usuario is null || usuario.DesativadoEm is not null || usuario.EmailConfirmadoEm is null
            || usuario.SessoesRevogadasEm >= inicioFluxo)
        {
            return null;
        }

        var sessao = criarSessao(usuario.Id);
        await contexto.Set<SessaoAcesso>()
            .Where(anterior => anterior.UsuarioId == usuario.Id
                && (anterior.RevogadaEm != null || anterior.ExpiraEm <= agora))
            .ExecuteDeleteAsync(cancelamento);
        contexto.Add(sessao);
        await contexto.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return sessao.Id;
    }

    public Task<SessaoAcesso?> BuscarSessaoAsync(Guid id, CancellationToken cancelamento)
    {
        return contexto.Set<SessaoAcesso>().AsNoTracking().SingleOrDefaultAsync(
            sessao => sessao.Id == id && sessao.RevogadaEm == null, cancelamento);
    }

    public async Task<bool> RenovarAsync(
        Guid id,
        Func<SessaoAcesso, CancellationToken, Task<bool>> renovar,
        CancellationToken cancelamento)
    {
        await using var transacao = await contexto.Database.BeginTransactionAsync(cancelamento);
        var registros = await contexto.Set<SessaoAcesso>()
            .FromSqlInterpolated($"SELECT * FROM sessoes_acesso WHERE Id = {id} FOR UPDATE")
            .ToListAsync(cancelamento);
        var sessao = registros.SingleOrDefault();
        if (sessao is null || sessao.RevogadaEm is not null)
        {
            return false;
        }

        var renovada = await renovar(sessao, cancelamento);
        await contexto.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return renovada;
    }

    public Task AtualizarAtividadeAsync(Guid id, DateTimeOffset agora, CancellationToken cancelamento)
    {
        return contexto.Set<SessaoAcesso>()
            .Where(sessao => sessao.Id == id && sessao.RevogadaEm == null && sessao.UltimaAtividadeEm < agora)
            .ExecuteUpdateAsync(atualizacao => atualizacao.SetProperty(sessao => sessao.UltimaAtividadeEm, agora),
                cancelamento);
    }

    public async Task EncerrarTodasAsync(
        Guid usuarioId, DateTimeOffset agora, string correlacao, CancellationToken cancelamento)
    {
        await using var transacao = await contexto.Database.BeginTransactionAsync(cancelamento);
        var usuario = await BloquearUsuarioAsync(usuarioId, cancelamento);
        if (usuario is null)
        {
            return;
        }

        usuario.RegistrarSaida(agora);
        var sessoes = await contexto.Set<SessaoAcesso>().FromSqlInterpolated($"""
            SELECT * FROM sessoes_acesso WHERE UsuarioId = {usuarioId} AND RevogadaEm IS NULL FOR UPDATE
            """).ToListAsync(cancelamento);
        foreach (var sessao in sessoes)
        {
            sessao.RevogadaEm = agora;
            sessao.CredencialProtegida = "";
        }

        Auditar(usuarioId, "encerrar_todas_sessoes", agora, correlacao);
        await contexto.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
    }

    public async Task<bool> AceitarTermosAsync(
        Guid usuarioId, string versao, DateTimeOffset agora, string correlacao, CancellationToken cancelamento)
    {
        await using var transacao = await contexto.Database.BeginTransactionAsync(cancelamento);
        var usuario = await BloquearUsuarioAsync(usuarioId, cancelamento);
        if (usuario is null || usuario.DesativadoEm is not null)
        {
            return false;
        }

        if (usuario.VersaoTermos != versao)
        {
            usuario.AceitarTermos(versao, agora);
            Auditar(usuarioId, "aceitar_termos", agora, correlacao);
            await contexto.SaveChangesAsync(cancelamento);
        }

        await transacao.CommitAsync(cancelamento);
        return true;
    }

    private async Task<Usuario?> BloquearUsuarioAsync(Guid id, CancellationToken cancelamento)
    {
        var usuarios = await contexto.Set<Usuario>()
            .FromSqlInterpolated($"SELECT * FROM usuarios WHERE Id = {id} FOR UPDATE")
            .ToListAsync(cancelamento);
        return usuarios.SingleOrDefault();
    }

    private void Auditar(Guid usuarioId, string acao, DateTimeOffset agora, string correlacao)
    {
        contexto.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            RegistroId = usuarioId,
            TipoRegistro = "acesso",
            Acao = acao,
            Resultado = "concluido",
            OcorridoEm = agora,
            Correlacao = correlacao
        });
    }
}
