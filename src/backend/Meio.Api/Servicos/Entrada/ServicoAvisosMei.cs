using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

/// <summary>Códigos dos avisos gerados pelo Meio. O par código e referência identifica a ocorrência.</summary>
internal static class CodigosAviso
{
    public const string Limite80 = "limite-80";
    public const string Limite100 = "limite-100";
    public const string Limite120 = "limite-120";
    public const string DasDisponivel = "das-disponivel";
    public const string DasPertoDoVencimento = "das-perto-vencimento";
    public const string DasVencido = "das-vencido";
    public const string NotaRejeitada = "nota-rejeitada";
    public const string NotaRetida = "nota-retida";
    public const string NotaEmMesDiferente = "nota-mes-diferente";
    public const string ProcuracaoPertoDoVencimento = "procuracao-perto-vencimento";
    public const string ProcuracaoInvalida = "procuracao-invalida";
    public const string DeclaracaoPendente = "declaracao-pendente";
    public const string DeclaracaoEmAtraso = "declaracao-atraso";
    public const string DeclaracaoRetificacao = "declaracao-retificacao";
    public const string TomadorUnicoNotaFixa = "tomador-unico";
    public const string Transicao2026 = "transicao-2026";
    public const string ContribuicaoPatronal = "contribuicao-patronal";
}

/// <summary>Textos fixos exibidos ao titular, conforme o documento de ajustes de 19/12/2026.</summary>
internal static class TextosAvisoMei
{
    public const string ExcessoAteVintePorCento = "Você passou do limite do MEI em até 20%. O desenquadramento vale a "
        + "partir de 1º de janeiro do ano que vem. A diferença de imposto é paga em janeiro, sem acréscimos. É preciso "
        + "comunicar o desenquadramento até o último dia útil do mês seguinte ao do excesso; a falta de comunicação "
        + "gera multa de R$ 50,00.";

    public const string ExcessoAcimaDeVintePorCento = "Você passou do limite do MEI em mais de 20%. O "
        + "desenquadramento vale desde 1º de janeiro deste ano.";

    public const string ExcessoAcimaDeVintePorCentoNaAbertura = "Você passou do limite do MEI em mais de 20%. O "
        + "desenquadramento vale desde a abertura da empresa.";

    public const string NotaEmMesDiferente = "Esta nota foi emitida em mês diferente do mês do serviço. A receita "
        + "conta na data do serviço e o lançamento foi enviado para revisão da equipe.";

    public const string ContribuicaoPatronal = "Pela sua ocupação, a empresa que contrata o seu serviço continua "
        + "obrigada à contribuição previdenciária patronal sobre ele (LC 123/2006, art. 18-B). Fale com a equipe "
        + "contábil se tiver dúvida.";

    public const string TomadorUnico = "Você emite nota mensal de valor fixo para um único cliente. Essa situação "
        + "pode caracterizar vínculo de emprego. Se quiser, peça o encaminhamento à equipe contábil.";

    public static string? Excesso(SituacaoExcessoLimite situacao) => situacao switch
    {
        SituacaoExcessoLimite.AteVintePorCento => ExcessoAteVintePorCento,
        SituacaoExcessoLimite.AcimaDeVintePorCento => ExcessoAcimaDeVintePorCento,
        SituacaoExcessoLimite.AcimaDeVintePorCentoNoAnoDeAbertura => ExcessoAcimaDeVintePorCentoNaAbertura,
        _ => null
    };

    public static string Transicao(SituacaoTransicao2027 situacao, decimal receita2026) => situacao switch
    {
        SituacaoTransicao2027.ContinuaMeiSemPedido => $"Sua receita de 2026 foi de {Moeda(receita2026)}. A empresa "
            + "continua MEI em 2027, sem pedido.",
        SituacaoTransicao2027.PodePedirNovaOpcao => $"Sua receita de 2026 foi de {Moeda(receita2026)}. A empresa não "
            + "continua MEI sozinha em 2027, mas pode pedir nova opção em janeiro de 2027. Fale com a equipe contábil.",
        SituacaoTransicao2027.NaoPodeOptar => $"Sua receita de 2026 foi de {Moeda(receita2026)}. A empresa não pode "
            + "optar pelo MEI em janeiro de 2027. Fale com a equipe contábil.",
        _ => $"Sua receita de 2026 foi de {Moeda(receita2026)}. A empresa continua MEI em 2027."
    };

    public static string Moeda(decimal valor) =>
        valor.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
}

/// <summary>Grava e encerra avisos sem repetir a mesma ocorrência.</summary>
internal sealed class ServicoAvisosMei(ContextoBancoMeio banco, TimeProvider relogio)
{
    /// <summary>Inclui o aviso se não houver outro aberto com o mesmo código e referência.</summary>
    /// <remarks>
    /// Com <paramref name="unicaVez"/>, o aviso não volta depois de encerrado pela operação (tomador único,
    /// transição de 2026, nota emitida em mês diferente).
    /// </remarks>
    public async Task GarantirAsync(Guid empresaId, string codigo, string? referencia, GravidadeAviso gravidade,
        string mensagem, string? atalho, CancellationToken cancelamento, bool unicaVez = false)
    {
        var pendenteNaMemoria = banco.ChangeTracker.Entries<Aviso>().Any(item => item.Entity.EmpresaId == empresaId
            && item.Entity.Codigo == codigo && item.Entity.Referencia == referencia
            && (unicaVez || item.Entity.ResolvidoEm == null) && item.State != EntityState.Deleted);
        if (pendenteNaMemoria || await banco.Set<Aviso>().AnyAsync(item => item.EmpresaId == empresaId
                && item.Codigo == codigo && item.Referencia == referencia
                && (unicaVez || item.ResolvidoEm == null), cancelamento))
        {
            return;
        }

        banco.Add(new Aviso
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Codigo = codigo,
            Referencia = referencia,
            Gravidade = gravidade,
            Mensagem = mensagem,
            Atalho = atalho,
            GeradoEm = relogio.GetUtcNow()
        });
    }

    /// <summary>Encerra os avisos abertos do código. Sem referência, encerra todas as ocorrências do código.</summary>
    public async Task EncerrarAsync(Guid empresaId, string codigo, string? referencia, CancellationToken cancelamento,
        bool todasAsReferencias = false)
    {
        var abertos = await banco.Set<Aviso>().Where(item => item.EmpresaId == empresaId && item.Codigo == codigo
                && item.ResolvidoEm == null && (todasAsReferencias || item.Referencia == referencia))
            .ToListAsync(cancelamento);
        Resolver(abertos);
    }

    /// <summary>Encerra os avisos abertos do código cuja referência não está entre as que continuam valendo.</summary>
    public async Task EncerrarForaDeAsync(Guid empresaId, string codigo, IReadOnlyCollection<string> vigentes,
        CancellationToken cancelamento)
    {
        var abertos = await banco.Set<Aviso>().Where(item => item.EmpresaId == empresaId && item.Codigo == codigo
            && item.ResolvidoEm == null).ToListAsync(cancelamento);
        Resolver(abertos.Where(item => item.Referencia is null || !vigentes.Contains(item.Referencia)));
    }

    private void Resolver(IEnumerable<Aviso> avisos)
    {
        var agora = relogio.GetUtcNow();
        foreach (var aviso in avisos)
        {
            aviso.ResolvidoEm = agora;
        }
    }
}
