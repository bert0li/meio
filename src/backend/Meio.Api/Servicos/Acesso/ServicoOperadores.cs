using System.Data;
using System.Linq.Expressions;
using Meio.Api.Seguranca;
using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Acesso;

internal sealed class ServicoOperadores(
    ContextoBancoMeio banco, ServicoContas contas, IConfiguration configuracao, TimeProvider relogio)
{
    private const int TamanhoPagina = 20;
    private static readonly Expression<Func<Usuario, UsuarioInternoPainelDto>> ProjetarOperador =
        item => new(item.Id, item.Nome, item.Email, item.DesativadoEm, item.EhAdm, item.EmailConfirmadoEm);

    private IQueryable<Usuario> ConsultarOperadores() =>
        banco.Set<Usuario>().AsNoTracking().Where(item => item.OperadorMei);

    public async Task<IResult> ListarAsync(int pagina, CancellationToken cancelamento)
    {
        if (pagina is < 1 or > 10000)
        {
            return TypedResults.Problem("Informe uma página válida.", statusCode: 400);
        }

        var operadores = await ConsultarOperadores().OrderBy(item => item.Nome).ThenBy(item => item.Id)
            .Skip((pagina - 1) * TamanhoPagina).Take(TamanhoPagina).Select(ProjetarOperador)
            .ToListAsync(cancelamento);
        return TypedResults.Ok(operadores);
    }

    public async Task<IResult> DetalharAsync(Guid id, CancellationToken cancelamento)
    {
        var operador = await ConsultarOperadores().Where(item => item.Id == id).Select(ProjetarOperador)
            .SingleOrDefaultAsync(cancelamento);
        return operador is null ? TypedResults.NotFound() : TypedResults.Ok(operador);
    }

    public async Task<IResult> CadastrarAsync(Guid autorId, CadastrarOperadorDto dados, CancellationToken cancelamento)
    {
        var nome = dados.Nome?.Trim();
        var email = dados.Email?.Trim();
        if (nome is not { Length: > 0 and <= 150 } || email is null || !ServicoContas.EmailValido(email))
        {
            return TypedResults.Problem("Informe o nome e um e-mail válido para o operador.", statusCode: 400);
        }

        var conta = contas.PrepararOperador(nome, email, dados.EhAdm);
        await using (var transacao = await banco.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelamento))
        {
            var autor = await BuscarOperadorParaAlteracaoAsync(autorId, cancelamento);
            if (!PodeAdministrar(autor))
            {
                return TypedResults.Forbid();
            }

            RegistrarAuditoria(autorId, conta.Id, "criar_operador",
                dados.EhAdm ? "administrador" : null, relogio.GetUtcNow());
            var resultado = await contas.GravarOperadorAsync(conta, cancelamento);
            if (resultado != ResultadoContaOperador.Criado)
            {
                return resultado == ResultadoContaOperador.Conflito
                    ? TypedResults.Problem("Este e-mail já está em uso.", statusCode: 409)
                    : TypedResults.Problem("Confira os dados do operador.", statusCode: 400);
            }

            await transacao.CommitAsync(cancelamento);
        }

        await contas.EnviarAtivacaoOperadorAsync(conta, cancelamento);
        var perfil = conta.Perfil!;
        return TypedResults.Created($"/api/operacao/mei/usuarios-internos/{perfil.Id}",
            new UsuarioInternoPainelDto(perfil.Id, perfil.Nome, perfil.Email, null, perfil.EhAdm, null));
    }

    public Task<IResult> EditarAsync(Guid autorId, Guid id, EditarOperadorDto dados, CancellationToken cancelamento)
    {
        var nome = dados.Nome?.Trim();
        return nome is { Length: > 0 and <= 150 }
            ? AlterarAsync(autorId, id, dados with
            {
                Nome = nome
            }, cancelamento)
            : Task.FromResult<IResult>(TypedResults.Problem("Informe o nome do operador.", statusCode: 400));
    }

    public Task<IResult> InativarAsync(Guid autorId, Guid id, CancellationToken cancelamento) =>
        AlterarAsync(autorId, id, null, cancelamento);

    private async Task<IResult> AlterarAsync(
        Guid autorId, Guid id, EditarOperadorDto? edicao, CancellationToken cancelamento)
    {
        await using var transacao = await banco.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancelamento);
        // A ordem é a mesma para todos os pedidos. O segundo pedido reavalia a lista após o primeiro concluir.
        var administradores = await banco.Set<Usuario>().FromSqlRaw("""
            SELECT * FROM usuarios WHERE OperadorMei = 1 AND ehAdm = 1 AND DesativadoEm IS NULL
            ORDER BY Id FOR UPDATE
            """).ToListAsync(cancelamento);
        if (!PodeAdministrar(administradores.Find(item => item.Id == autorId)))
        {
            return TypedResults.Forbid();
        }

        var operador = administradores.Find(item => item.Id == id)
            ?? await BuscarOperadorParaAlteracaoAsync(id, cancelamento);
        if (operador is null)
        {
            return TypedResults.NotFound();
        }

        if (operador.DesativadoEm.HasValue)
        {
            return edicao is null
                ? TypedResults.NoContent()
                : TypedResults.Problem("O operador está inativo.", statusCode: 409);
        }

        if (operador.EhAdm && edicao is not { EhAdm: true } && operador.EmailConfirmadoEm.HasValue
            && !administradores.Exists(item => item.Id != id && item.EmailConfirmadoEm.HasValue))
        {
            return TypedResults.Problem(
                "Ative outro administrador antes de inativar este operador ou retirar sua permissão.", statusCode: 409);
        }

        var agora = relogio.GetUtcNow();
        if (edicao is null)
        {
            operador.Inativar(agora);
            await banco.Set<SessaoAcesso>().Where(item => item.UsuarioId == id && item.RevogadaEm == null)
                .ExecuteUpdateAsync(atualizar => atualizar.SetProperty(item => item.RevogadaEm, agora)
                    .SetProperty(item => item.CredencialProtegida, ""), cancelamento);
            RegistrarAuditoria(autorId, id, "inativar_operador", null, agora);
        }
        else
        {
            var permissaoMudou = operador.EhAdm != edicao.EhAdm;
            operador.AtualizarOperador(edicao.Nome, edicao.EhAdm);
            RegistrarAuditoria(autorId, id, "editar_operador",
                permissaoMudou ? (edicao.EhAdm ? "administrador_concedido" : "administrador_retirado") : null, agora);
        }

        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return TypedResults.NoContent();
    }

    private bool PodeAdministrar(Usuario? operador) =>
        operador is { EhAdm: true, DesativadoEm: null, EmailConfirmadoEm: not null }
        && AutenticacaoMeio.AceitouTermos(operador, configuracao["Cadastro:VersaoTermos"]);

    private async Task<Usuario?> BuscarOperadorParaAlteracaoAsync(Guid id, CancellationToken cancelamento)
    {
        var operadores = await banco.Set<Usuario>().FromSqlInterpolated(
            $"SELECT * FROM usuarios WHERE Id = {id} AND OperadorMei = 1 FOR UPDATE").ToListAsync(cancelamento);
        return operadores.SingleOrDefault();
    }

    private void RegistrarAuditoria(Guid autorId, Guid id, string acao, string? motivo, DateTimeOffset agora)
    {
        banco.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = autorId,
            RegistroId = id,
            TipoRegistro = "operador",
            Acao = acao,
            Resultado = "concluido",
            Motivo = motivo,
            OcorridoEm = agora
        });
    }
}
