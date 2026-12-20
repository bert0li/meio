using Meio.Application.Dtos.Mei;
using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

/// <summary>Entrega da declaração anual feita fora do Meio, com o recibo em base64.</summary>
public sealed record RegistroEntregaDeclaracaoMei(int AnoReferencia, DateOnly DataEntrega, bool TeveEmpregado,
    AnexoMei Recibo);

/// <summary>Linha da tela Declaração anual.</summary>
public sealed record DeclaracaoAnoPainelDto(int AnoReferencia, decimal ReceitaTotal, bool? TeveEmpregado,
    DateOnly Prazo, SituacaoDeclaracaoAnual Situacao, DateTimeOffset? EntregueEm, Guid? ReciboId,
    DateOnly? FimPeriodoMei, string? Orientacao);

/// <summary>Situação da declaração anual de um ano.</summary>
public enum SituacaoDeclaracaoAnual
{
    NoPrazo,
    EmAtraso,
    Entregue
}

/// <summary>Tela Declaração anual: uma linha por ano e registro de entrega feita fora do Meio (item 4.2).</summary>
internal sealed class ServicoDeclaracaoAnualMei(
    ContextoBancoMeio banco,
    IUnidadeDeTrabalho unidade,
    ServicoAvisosMei avisos,
    ServicoReceitasMei receitas,
    RegrasFiscais fiscais,
    ArmazenamentoDocumentosMei armazenamento,
    TimeProvider relogio)
{
    private const int AnosExibidos = 5;

    private DateOnly Hoje => DateOnly.FromDateTime(relogio.GetUtcNow().ToOffset(TimeSpan.FromHours(-3)).DateTime);

    public async Task<IResult> ListarAsync(Guid empresaId, CancellationToken cancelamento)
    {
        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        var hoje = Hoje;
        var ultimoAno = empresa.DataBaixa?.Year == hoje.Year ? hoje.Year : hoje.Year - 1;
        if (empresa.DataBaixa is { } baixa && baixa.Year < ultimoAno)
        {
            ultimoAno = baixa.Year;
        }

        var primeiroAno = Math.Max(empresa.DataAbertura.Year, ultimoAno - AnosExibidos + 1);
        var declaracoes = await banco.Set<DeclaracaoAnual>().AsNoTracking().Where(item => item.EmpresaId == empresaId)
            .ToListAsync(cancelamento);
        var linhas = new List<DeclaracaoAnoPainelDto>();
        for (var ano = ultimoAno; ano >= primeiroAno; ano--)
        {
            var registro = declaracoes.Where(item => item.AnoReferencia == ano)
                .OrderByDescending(item => item.TransmitidaEm).FirstOrDefault();
            var prazo = fiscais.ObterPrazoDeclaracao(ano, empresa.DataBaixa);
            var situacao = registro?.TransmitidaEm is not null ? SituacaoDeclaracaoAnual.Entregue
                : hoje > prazo ? SituacaoDeclaracaoAnual.EmAtraso : SituacaoDeclaracaoAnual.NoPrazo;
            var fimPeriodo = empresa.DataSaidaMei?.Year == ano ? empresa.DataSaidaMei : null;
            linhas.Add(new(ano, await receitas.TotalDoAnoAsync(empresaId, ano, cancelamento), registro?.TeveEmpregado,
                prazo, situacao, registro?.TransmitidaEm, registro?.DocumentoReciboId, fimPeriodo,
                Orientar(situacao, prazo, fimPeriodo)));
        }

        return TypedResults.Ok(linhas);
    }

    public async Task<IResult> RegistrarEntregaAsync(Guid empresaId, Guid usuarioId, RegistroEntregaDeclaracaoMei dados,
        CancellationToken cancelamento)
    {
        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        var hoje = Hoje;
        if (dados.AnoReferencia < empresa.DataAbertura.Year || dados.AnoReferencia >= hoje.Year
                && empresa.DataBaixa?.Year != dados.AnoReferencia
            || dados.DataEntrega == default || dados.DataEntrega > hoje || dados.DataEntrega.Year < dados.AnoReferencia
            || !ArmazenamentoDocumentosMei.Valido(dados.Recibo, out var conteudo))
        {
            return TypedResults.Problem("Informe o ano, a data de entrega até hoje e o recibo em PDF, PNG ou JPG de "
                + "até 5 MB.", statusCode: 400);
        }

        if (await banco.Set<DeclaracaoAnual>().AnyAsync(item => item.EmpresaId == empresaId
                && item.AnoReferencia == dados.AnoReferencia && item.TransmitidaEm != null, cancelamento))
        {
            return TypedResults.Problem("A entrega deste ano já está registrada.", statusCode: 409);
        }

        if (!armazenamento.Configurado)
        {
            return TypedResults.Problem("O armazenamento de documentos não está configurado.", statusCode: 503);
        }

        var documento = await armazenamento.GuardarAsync(empresaId, dados.Recibo, conteudo, cancelamento);
        var agora = relogio.GetUtcNow();
        var declaracao = new DeclaracaoAnual
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            AnoReferencia = dados.AnoReferencia,
            FaturamentoDeclarado = await receitas.TotalDoAnoAsync(empresaId, dados.AnoReferencia, cancelamento),
            TeveEmpregado = dados.TeveEmpregado,
            ConfirmadaEm = agora,
            TransmitidaEm = new DateTimeOffset(dados.DataEntrega.ToDateTime(new TimeOnly(12, 0)), TimeSpan.FromHours(-3)),
            DocumentoReciboId = documento.Id,
            EntregueForaDoMei = true
        };
        banco.Add(documento);
        banco.Add(declaracao);
        var referencia = dados.AnoReferencia.ToString();
        await avisos.EncerrarAsync(empresaId, CodigosAviso.DeclaracaoPendente, referencia, cancelamento);
        await avisos.EncerrarAsync(empresaId, CodigosAviso.DeclaracaoEmAtraso, referencia, cancelamento);
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            RegistroId = declaracao.Id,
            Acao = "registrar-entrega-fora-do-meio",
            TipoRegistro = nameof(DeclaracaoAnual),
            Resultado = "registrado",
            OcorridoEm = agora
        });
        await unidade.SalvarAsync(cancelamento);
        return TypedResults.Created($"/api/mei/empresas/{empresaId}/declaracoes-anuais/{declaracao.Id}",
            new
            {
                declaracao.Id
            });
    }

    private static string? Orientar(SituacaoDeclaracaoAnual situacao, DateOnly prazo, DateOnly? fimPeriodo)
    {
        var periodo = fimPeriodo is { } fim
            ? $" A declaração cobre só o período em que a empresa foi MEI, até {fim:dd/MM/yyyy}."
            : "";
        return situacao switch
        {
            SituacaoDeclaracaoAnual.EmAtraso => $"Prazo encerrado em {prazo:dd/MM/yyyy}. Entregue a declaração no "
                + "serviço oficial. A entrega fora do prazo gera multa de 2% ao mês, limitada a 20%, com mínimo de "
                + "R$ 50,00. Depois, registre aqui a data e o recibo." + periodo,
            SituacaoDeclaracaoAnual.NoPrazo => $"Entregue até {prazo:dd/MM/yyyy} no serviço oficial e registre aqui a "
                + "data e o recibo." + periodo,
            _ => periodo.Length > 0 ? periodo.Trim() : null
        };
    }
}
