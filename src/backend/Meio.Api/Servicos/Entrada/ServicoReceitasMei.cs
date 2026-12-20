using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

/// <summary>Receita sem nota ou faturamento anterior informado pelo titular.</summary>
public sealed record LancamentoReceitaMei(OrigemReceita Origem, decimal Valor, DateOnly InicioPeriodo,
    DateOnly FimPeriodo, string? Descricao = null, TipoClienteReceita? TipoCliente = null);

/// <summary>Lançamento de receita exibido na tela Receitas.</summary>
public sealed record ReceitaPainelDto(Guid Id, OrigemReceita Origem, decimal Valor, DateOnly InicioPeriodo,
    DateOnly FimPeriodo, string? Descricao, TipoClienteReceita? TipoCliente, DateOnly? DataEmissaoNota,
    DateOnly? DataPrestacao, string? NumeroNota, bool RevisaoPendente, bool Estornado, bool Editavel);

/// <summary>Lançamento marcado para revisão da operação.</summary>
public sealed record ReceitaRevisaoPainelDto(Guid EmpresaId, Guid Id, string Empresa, string Cnpj, decimal Valor,
    DateOnly DataReceita, DateOnly? DataEmissaoNota, DateOnly? DataPrestacao, string? Tomador);

/// <summary>Lançamento gravado com período em dois anos, fora do total dos dois anos.</summary>
public sealed record ReceitaEntreAnosDto(Guid EmpresaId, Guid Id, string Empresa, string Cnpj, OrigemReceita Origem,
    decimal Valor, DateOnly InicioPeriodo, DateOnly FimPeriodo);

/// <summary>
/// Inclusão, edição e exclusão de receita sem nota e de faturamento anterior, com auditoria (itens 1.2 e 1.4 do
/// documento de ajustes), e revisão dos lançamentos de nota emitida em mês diferente do serviço (item 1.1).
/// </summary>
internal sealed class ServicoReceitasMei(
    ContextoBancoMeio banco,
    IUnidadeDeTrabalho unidade,
    ServicoAvisosMei avisos,
    TimeProvider relogio)
{
    private const int TamanhoPagina = 20;
    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    private DateOnly Hoje => DateOnly.FromDateTime(relogio.GetUtcNow().ToOffset(Brasilia).DateTime);

    public async Task<IReadOnlyList<ReceitaPainelDto>> ListarAsync(Guid empresaId, int pagina,
        CancellationToken cancelamento)
    {
        var registros = await (from lancamento in banco.Set<LancamentoReceita>().AsNoTracking()
                               join nota in banco.Set<NotaFiscal>() on new
                               {
                                   lancamento.EmpresaId,
                                   Id = lancamento.NotaFiscalId
                               } equals new
                               {
                                   nota.EmpresaId,
                                   Id = (Guid?)nota.Id
                               } into notas
                               from nota in notas.DefaultIfEmpty()
                               join pedido in banco.Set<PedidoNotaFiscal>() on new
                               {
                                   EmpresaId = nota == null ? Guid.Empty : nota.EmpresaId,
                                   Id = nota == null ? Guid.Empty : nota.PedidoNotaFiscalId
                               } equals new
                               {
                                   pedido.EmpresaId,
                                   pedido.Id
                               } into pedidos
                               from pedido in pedidos.DefaultIfEmpty()
                               where lancamento.EmpresaId == empresaId
                               orderby lancamento.FimPeriodo descending, lancamento.InicioPeriodo descending,
                                   lancamento.RegistradoEm descending, lancamento.Id
                               select new ReceitaPainelDto(lancamento.Id, lancamento.Origem, lancamento.Valor,
                                   lancamento.InicioPeriodo, lancamento.FimPeriodo,
                                   lancamento.Descricao ?? (pedido == null ? null : pedido.NomeTomadorNaEmissao),
                                   lancamento.TipoCliente, lancamento.DataEmissaoNota,
                                   pedido == null ? null : pedido.DataPrestacao, nota == null ? null : nota.Numero,
                                   lancamento.RevisaoPendente, lancamento.EstornadoEm != null,
                                   lancamento.Origem != OrigemReceita.NotaFiscal))
            .Skip((pagina - 1) * TamanhoPagina).Take(TamanhoPagina).ToListAsync(cancelamento);
        return registros;
    }

    public Task<decimal> TotalDoAnoAsync(Guid empresaId, int ano, CancellationToken cancelamento)
    {
        var inicio = new DateOnly(ano, 1, 1);
        var fim = new DateOnly(ano, 12, 31);
        return banco.Set<LancamentoReceita>().Where(item => item.EmpresaId == empresaId && item.EstornadoEm == null
                && item.InicioPeriodo >= inicio && item.FimPeriodo <= fim)
            .SumAsync(item => item.Valor, cancelamento);
    }

    public async Task<IResult> IncluirAsync(Guid empresaId, Guid usuarioId, LancamentoReceitaMei dados,
        CancellationToken cancelamento)
    {
        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        var erro = await ValidarAsync(empresa, dados, null, cancelamento);
        if (erro is not null)
        {
            return TypedResults.Problem(erro, statusCode: 400);
        }

        var lancamento = new LancamentoReceita
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Origem = dados.Origem,
            Valor = dados.Valor,
            InicioPeriodo = dados.InicioPeriodo,
            FimPeriodo = dados.FimPeriodo,
            Descricao = Normalizar(dados.Descricao),
            TipoCliente = dados.Origem == OrigemReceita.ReceitaExterna ? dados.TipoCliente : null,
            RegistradoEm = relogio.GetUtcNow()
        };
        banco.Add(lancamento);
        await AvisarRetificacaoAsync(empresaId, [lancamento.InicioPeriodo.Year], cancelamento);
        Auditar(empresaId, usuarioId, lancamento.Id, "cadastrar");
        await unidade.SalvarAsync(cancelamento);
        return TypedResults.Created($"/api/mei/empresas/{empresaId}/receitas/{lancamento.Id}", new
        {
            lancamento.Id
        });
    }

    public async Task<IResult> EditarAsync(Guid empresaId, Guid usuarioId, Guid id, LancamentoReceitaMei dados,
        CancellationToken cancelamento)
    {
        var lancamento = await BuscarEditavelAsync(empresaId, id, cancelamento);
        if (lancamento is null)
        {
            return TypedResults.NotFound();
        }

        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        var erro = dados.Origem != lancamento.Origem
            ? "A origem do lançamento não pode ser trocada. Exclua e lance de novo."
            : await ValidarAsync(empresa, dados, id, cancelamento);
        if (erro is not null)
        {
            return TypedResults.Problem(erro, statusCode: 400);
        }

        var anos = new[] { lancamento.InicioPeriodo.Year, dados.InicioPeriodo.Year };
        lancamento.Valor = dados.Valor;
        lancamento.InicioPeriodo = dados.InicioPeriodo;
        lancamento.FimPeriodo = dados.FimPeriodo;
        lancamento.Descricao = Normalizar(dados.Descricao);
        lancamento.TipoCliente = dados.Origem == OrigemReceita.ReceitaExterna ? dados.TipoCliente : null;
        await AvisarRetificacaoAsync(empresaId, anos, cancelamento);
        Auditar(empresaId, usuarioId, id, "editar");
        await unidade.SalvarAsync(cancelamento);
        return TypedResults.NoContent();
    }

    public async Task<IResult> ExcluirAsync(Guid empresaId, Guid usuarioId, Guid id, CancellationToken cancelamento)
    {
        var lancamento = await BuscarEditavelAsync(empresaId, id, cancelamento);
        if (lancamento is null)
        {
            return TypedResults.NotFound();
        }

        banco.Remove(lancamento);
        await AvisarRetificacaoAsync(empresaId, [lancamento.InicioPeriodo.Year], cancelamento);
        Auditar(empresaId, usuarioId, id, "excluir");
        await unidade.SalvarAsync(cancelamento);
        return TypedResults.NoContent();
    }

    /// <summary>Lançamentos gravados antes da trava, com período em dois anos, para correção antes do teste.</summary>
    public Task<List<ReceitaEntreAnosDto>> ListarEntreAnosAsync(CancellationToken cancelamento) =>
        (from lancamento in banco.Set<LancamentoReceita>().AsNoTracking()
         join empresa in banco.Set<Empresa>() on lancamento.EmpresaId equals empresa.Id
         where lancamento.InicioPeriodo.Year != lancamento.FimPeriodo.Year
         orderby empresa.RazaoSocial, lancamento.InicioPeriodo
         select new ReceitaEntreAnosDto(empresa.Id, lancamento.Id, empresa.RazaoSocial, empresa.Cnpj,
             lancamento.Origem, lancamento.Valor, lancamento.InicioPeriodo, lancamento.FimPeriodo))
        .ToListAsync(cancelamento);

    public IQueryable<ReceitaRevisaoPainelDto> EmRevisao() =>
        from lancamento in banco.Set<LancamentoReceita>().AsNoTracking()
        join empresa in banco.Set<Empresa>() on lancamento.EmpresaId equals empresa.Id
        join nota in banco.Set<NotaFiscal>() on new
        {
            lancamento.EmpresaId,
            Id = lancamento.NotaFiscalId
        }
            equals new
            {
                nota.EmpresaId,
                Id = (Guid?)nota.Id
            }
        join pedido in banco.Set<PedidoNotaFiscal>() on new
        {
            nota.EmpresaId,
            Id = nota.PedidoNotaFiscalId
        }
            equals new
            {
                pedido.EmpresaId,
                pedido.Id
            }
        where lancamento.RevisaoPendente && lancamento.EstornadoEm == null
        orderby lancamento.RegistradoEm, lancamento.Id
        select new ReceitaRevisaoPainelDto(empresa.Id, lancamento.Id, empresa.RazaoSocial, empresa.Cnpj,
            lancamento.Valor, lancamento.InicioPeriodo, lancamento.DataEmissaoNota, pedido.DataPrestacao,
            pedido.NomeTomadorNaEmissao);

    /// <summary>Registra a revisão da operação e encerra o aviso de nota emitida em mês diferente.</summary>
    public async Task<IResult> ConcluirRevisaoAsync(Guid empresaId, Guid id, Guid operadorId,
        CancellationToken cancelamento)
    {
        var lancamento = await banco.Set<LancamentoReceita>()
            .SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.Id == id, cancelamento);
        if (lancamento is null)
        {
            return TypedResults.NotFound();
        }

        lancamento.RevisaoPendente = false;
        lancamento.RevisadoEm = relogio.GetUtcNow();
        await avisos.EncerrarAsync(empresaId, CodigosAviso.NotaEmMesDiferente, id.ToString("N"), cancelamento);
        Auditar(empresaId, operadorId, id, "revisar");
        await unidade.SalvarAsync(cancelamento);
        return TypedResults.NoContent();
    }

    /// <summary>Gera aviso de retificação quando a receita muda em ano com declaração anual entregue.</summary>
    public async Task AvisarRetificacaoAsync(Guid empresaId, IEnumerable<int> anos, CancellationToken cancelamento)
    {
        foreach (var ano in anos.Distinct())
        {
            var entregue = await banco.Set<DeclaracaoAnual>().AnyAsync(item => item.EmpresaId == empresaId
                && item.AnoReferencia == ano && item.TransmitidaEm != null, cancelamento);
            if (entregue)
            {
                await avisos.GarantirAsync(empresaId, CodigosAviso.DeclaracaoRetificacao, ano.ToString(),
                    GravidadeAviso.Atencao, $"A receita de {ano} mudou depois da entrega da declaração anual. A "
                    + "declaração pode precisar de retificação. Fale com a equipe contábil.", "declaracoes-anuais",
                    cancelamento);
            }
        }
    }

    private async Task<string?> ValidarAsync(Empresa empresa, LancamentoReceitaMei dados, Guid? ignorar,
        CancellationToken cancelamento)
    {
        var descricao = Normalizar(dados.Descricao);
        if (dados.Origem is not (OrigemReceita.FaturamentoAnterior or OrigemReceita.ReceitaExterna))
        {
            return "Só é possível lançar receita sem nota ou faturamento anterior.";
        }

        if (dados.Valor <= 0 || dados.Valor > 1_000_000_000 || decimal.Round(dados.Valor, 2) != dados.Valor)
        {
            return "Informe um valor maior que zero, com até duas casas decimais.";
        }

        if (dados.InicioPeriodo == default || dados.FimPeriodo < dados.InicioPeriodo)
        {
            return "Confira o início e o fim do período.";
        }

        if (dados.InicioPeriodo.Year != dados.FimPeriodo.Year)
        {
            return "O período precisa ficar dentro de um único ano. Faça um lançamento para cada ano.";
        }

        if (dados.InicioPeriodo < empresa.DataAbertura || dados.FimPeriodo > Hoje)
        {
            return "O período precisa ficar entre a abertura da empresa e hoje.";
        }

        if (descricao?.Length > 500)
        {
            return "A descrição pode ter até 500 caracteres.";
        }

        if (dados.Origem == OrigemReceita.ReceitaExterna)
        {
            return dados.InicioPeriodo != dados.FimPeriodo || descricao is null || dados.TipoCliente is null
                || !Enum.IsDefined(dados.TipoCliente.Value)
                ? "Na receita sem nota, informe a data, o valor, a descrição e o tipo de cliente."
                : null;
        }

        var cadastro = DateOnly.FromDateTime(empresa.CriadaEm.ToOffset(Brasilia).DateTime);
        if (dados.FimPeriodo > cadastro)
        {
            return "O faturamento anterior não pode passar da data de cadastro no Meio "
                + $"({cadastro:dd/MM/yyyy}).";
        }

        var sobreposto = await banco.Set<LancamentoReceita>().AnyAsync(item => item.EmpresaId == empresa.Id
            && item.Origem == OrigemReceita.FaturamentoAnterior && item.Id != ignorar
            && item.InicioPeriodo <= dados.FimPeriodo && item.FimPeriodo >= dados.InicioPeriodo, cancelamento);
        return sobreposto ? "O período coincide com outro faturamento anterior já lançado." : null;
    }

    private Task<LancamentoReceita?> BuscarEditavelAsync(Guid empresaId, Guid id, CancellationToken cancelamento) =>
        banco.Set<LancamentoReceita>().SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.Id == id
            && item.Origem != OrigemReceita.NotaFiscal, cancelamento);

    private static string? Normalizar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private void Auditar(Guid empresaId, Guid usuarioId, Guid id, string acao) =>
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            RegistroId = id,
            Acao = acao,
            TipoRegistro = nameof(LancamentoReceita),
            Resultado = "registrado",
            OcorridoEm = relogio.GetUtcNow()
        });
}
