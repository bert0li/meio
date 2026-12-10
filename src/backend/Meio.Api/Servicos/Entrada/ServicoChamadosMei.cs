using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

internal sealed class ServicoChamadosMei(ContextoBancoMeio banco, TimeProvider relogio)
{
    public async Task<IResult> AbrirAsync(
        Guid empresaId, Guid usuarioId, AbrirChamadoMei dados, CancellationToken cancelamento)
    {
        if (dados.Assunto is not ("Cadastro" or "Nota" or "DAS" or "Pagamento do plano" or "Outro")
            || !MensagemValida(dados.Mensagem))
        {
            return TypedResults.Problem("Informe um assunto e uma mensagem de até 2.000 caracteres.", statusCode: 400);
        }

        var chamado = new Chamado
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            AbertoPorId = usuarioId,
            Assunto = dados.Assunto,
            AbertoEm = relogio.GetUtcNow()
        };
        banco.Add(chamado);
        AdicionarMensagem(chamado, usuarioId, dados.Mensagem, false);
        await banco.SaveChangesAsync(cancelamento);
        return TypedResults.Created($"/api/mei/empresas/{empresaId}/chamados/{chamado.Id}", Projetar(chamado));
    }

    public async Task<IResult> ListarAsync(Guid? empresaId, int pagina, CancellationToken cancelamento)
    {
        if (pagina is < 1 or > 10000)
        {
            return TypedResults.Problem("Informe uma página válida.", statusCode: 400);
        }

        var registros = await Consultar(empresaId).AsNoTracking()
            .OrderByDescending(chamado => chamado.AbertoEm).ThenBy(chamado => chamado.Id)
            .Skip((pagina - 1) * 20).Take(20).ToListAsync(cancelamento);
        return TypedResults.Ok(registros.Select(Projetar).ToArray());
    }

    public async Task<IResult> DetalharAsync(Guid? empresaId, Guid id, CancellationToken cancelamento)
    {
        var chamado = await Consultar(empresaId).AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancelamento);
        if (chamado is null)
        {
            return TypedResults.NotFound();
        }

        var mensagens = await banco.Set<MensagemChamado>().AsNoTracking()
            .Where(item => item.EmpresaId == chamado.EmpresaId && item.ChamadoId == id)
            .OrderByDescending(item => item.EnviadaEm).ThenByDescending(item => item.Id)
            .Take(100).OrderBy(item => item.EnviadaEm).ThenBy(item => item.Id)
            .Select(item => new MensagemChamadoMeiDto(item.Texto, item.EnviadaEm, item.DaEquipe))
            .ToListAsync(cancelamento);
        return TypedResults.Ok(new ConversaChamadoMeiDto(Projetar(chamado), mensagens));
    }

    public async Task<IResult> ResponderAsync(Guid? empresaId, Guid id, Guid usuarioId,
        ResponderChamadoMei dados, CancellationToken cancelamento)
    {
        if (!MensagemValida(dados.Mensagem))
        {
            return TypedResults.Problem("Informe uma mensagem de até 2.000 caracteres.", statusCode: 400);
        }

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var chamado = await BuscarParaAlterarAsync(empresaId, id, cancelamento);
        if (chamado is null)
        {
            return TypedResults.NotFound();
        }

        if (chamado.Situacao == SituacaoChamado.Resolvido)
        {
            return TypedResults.Problem("O chamado já foi resolvido.", statusCode: 409);
        }

        var daEquipe = empresaId is null;
        AdicionarMensagem(chamado, usuarioId, dados.Mensagem, daEquipe);
        if (!daEquipe && chamado.Situacao == SituacaoChamado.AguardandoCliente)
        {
            RegistrarSituacao(chamado, usuarioId, SituacaoChamado.EmAtendimento, "retomar-apos-resposta");
        }
        else if (daEquipe && chamado.Situacao == SituacaoChamado.EmAtendimento)
        {
            RegistrarSituacao(chamado, usuarioId, SituacaoChamado.AguardandoCliente, "aguardar-apos-resposta-da-equipe");
        }

        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return TypedResults.NoContent();
    }

    public async Task<IResult> AtualizarAsync(Guid id, Guid usuarioId,
        AlterarSituacaoChamadoMei dados, CancellationToken cancelamento)
    {
        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var chamado = await BuscarParaAlterarAsync(null, id, cancelamento);
        if (chamado is null)
        {
            return TypedResults.NotFound();
        }

        chamado.ResponsavelId ??= usuarioId;
        RegistrarSituacao(chamado, usuarioId, dados.Situacao, "alterar-situacao");
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return TypedResults.NoContent();
    }

    private async Task<Chamado?> BuscarParaAlterarAsync(Guid? empresaId, Guid id, CancellationToken cancelamento)
    {
        var chamados = banco.Set<Chamado>();
        var consulta = empresaId is { } empresa
            ? chamados.FromSqlInterpolated(
                $"SELECT * FROM chamados WHERE Id = {id} AND EmpresaId = {empresa} FOR UPDATE")
            : chamados.FromSqlInterpolated($"SELECT * FROM chamados WHERE Id = {id} FOR UPDATE");
        var registros = await consulta.ToListAsync(cancelamento);
        return registros.SingleOrDefault();
    }

    private void RegistrarSituacao(Chamado chamado, Guid usuarioId, SituacaoChamado situacao, string acao)
    {
        chamado.Situacao = situacao;
        banco.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            EmpresaId = chamado.EmpresaId,
            UsuarioId = usuarioId,
            RegistroId = chamado.Id,
            TipoRegistro = nameof(Chamado),
            Acao = acao,
            Resultado = situacao.ToString(),
            OcorridoEm = relogio.GetUtcNow()
        });
    }

    private IQueryable<Chamado> Consultar(Guid? empresaId)
    {
        var chamados = banco.Set<Chamado>();
        return empresaId is { } empresa ? chamados.Where(item => item.EmpresaId == empresa) : chamados;
    }

    private void AdicionarMensagem(Chamado chamado, Guid usuarioId, string texto, bool daEquipe)
    {
        banco.Add(new MensagemChamado
        {
            Id = Guid.NewGuid(),
            EmpresaId = chamado.EmpresaId,
            ChamadoId = chamado.Id,
            AutorId = usuarioId,
            Texto = texto.Trim(),
            EnviadaEm = relogio.GetUtcNow(),
            DaEquipe = daEquipe
        });
    }

    private static bool MensagemValida(string? texto) => texto?.Trim().Length is >= 1 and <= 2000;

    private static ChamadoMeiDto Projetar(Chamado chamado) =>
        new(chamado.Id, chamado.Assunto, chamado.AbertoEm, chamado.Situacao, chamado.ResponsavelId);
}
