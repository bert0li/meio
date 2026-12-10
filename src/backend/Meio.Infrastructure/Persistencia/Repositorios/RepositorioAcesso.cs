using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Meio.Infrastructure.Persistencia.Repositorios;

public sealed class RepositorioAcesso(ContextoBancoMeio contexto) : IRepositorioAcesso
{
    public async Task<Guid?> AbrirAsync(
        IdentidadeExterna identidade,
        DateTimeOffset inicioFluxo,
        DateTimeOffset agora,
        Func<Guid, SessaoAcesso> criarSessao,
        CancellationToken cancelamento)
    {
        await using var transacao = await contexto.Database.BeginTransactionAsync(cancelamento);
        var encontrados = await contexto.Set<Usuario>().FromSqlInterpolated($"""
            SELECT * FROM usuarios
            WHERE EmissorIdentidade = {identidade.Emissor} AND SujeitoIdentidade = {identidade.Sujeito}
            FOR UPDATE
            """).ToListAsync(cancelamento);
        var usuario = encontrados.SingleOrDefault();
        if (usuario is null)
        {
            usuario = new Usuario
            {
                Id = Guid.NewGuid(),
                Nome = identidade.Nome,
                Email = identidade.Email,
                CriadoEm = agora,
                EmissorIdentidade = identidade.Emissor,
                SujeitoIdentidade = identidade.Sujeito
            };
            usuario.ConfirmarEmail(agora);
            contexto.Add(usuario);
        }

        if (usuario.DesativadoEm is not null || usuario.SessoesRevogadasEm >= inicioFluxo)
        {
            return null;
        }

        var sessao = criarSessao(usuario.Id);
        contexto.Add(sessao);
        try
        {
            await contexto.SaveChangesAsync(cancelamento);
            await transacao.CommitAsync(cancelamento);
            return sessao.Id;
        }
        catch (DbUpdateException excecao) when (excecao.InnerException is MySqlException { Number: 1062 })
        {
            // Um cadastro concorrente ou endereço já em uso requer outro fluxo de entrada.
            return null;
        }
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

    public async Task<IReadOnlyList<SessaoAcesso>> BuscarCredenciaisRevogadasAsync(
        DateTimeOffset agora, DateTimeOffset inatividade, CancellationToken cancelamento)
    {
        await contexto.Set<SessaoAcesso>()
            .Where(sessao => sessao.RevogadaEm == null
                && (sessao.ExpiraEm <= agora || sessao.UltimaAtividadeEm <= inatividade))
            .ExecuteUpdateAsync(atualizacao => atualizacao.SetProperty(sessao => sessao.RevogadaEm, agora),
                cancelamento);

        return await contexto.Set<SessaoAcesso>().AsNoTracking()
            .Where(sessao => sessao.RevogadaEm != null && sessao.CredencialProtegida != "")
            .OrderBy(sessao => sessao.RevogadaEm)
            .Take(20)
            .ToListAsync(cancelamento);
    }

    public Task LimparCredencialAsync(Guid id, CancellationToken cancelamento)
    {
        return contexto.Set<SessaoAcesso>()
            .Where(sessao => sessao.Id == id && sessao.RevogadaEm != null)
            .ExecuteUpdateAsync(atualizacao => atualizacao.SetProperty(sessao => sessao.CredencialProtegida, ""),
                cancelamento);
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
