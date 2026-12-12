using System.Text.Json;
using Meio.Application.Interfaces;
using Meio.Domain.Entidade;

namespace Meio.Infrastructure.Integracoes.Das;

/// <summary>Reproduz localmente o formato de arrecadação do MEI publicado pelo Serpro.</summary>
public sealed class ConsultaPagtowebSimulada : IConsultaPagtowebSimulada
{
    private static readonly JsonSerializerOptions Opcoes = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public DateOnly? LocalizarPagamento(EventoDasSimulado guia, DateOnly emissao, DateOnly hoje)
    {
        var vesperaDoVencimento = guia.Vencimento!.Value.AddDays(-1);
        var dataExemplo = vesperaDoVencimento < emissao ? emissao : vesperaDoVencimento;
        var arrecadacao = dataExemplo < hoje ? dataExemplo : hoje;
        var documento = guia.Id.ToString("N");
        var valor = guia.Valor!.Value;
        var pagamento = new Pagamento(
            documento,
            new CodigoPagtoweb("9"),
            NoFusoDoExemplo(guia.MesReferencia),
            NoFusoDoExemplo(arrecadacao),
            valor,
            [new Receita(new CodigoPagtoweb("151"))]);
        var dados = JsonSerializer.Serialize(new[] { pagamento }, Opcoes);
        var retorno = JsonSerializer.Serialize(new Envelope(200, dados), Opcoes);

        return LerPagamento(retorno, documento, guia.MesReferencia, valor, emissao, hoje);
    }

    /// <summary>Extrai a data de um único pagamento MEI compatível com a guia esperada.</summary>
    /// <param name="retorno">Envelope do PAGTOWEB com os dados serializados como texto.</param>
    /// <param name="documento">Número do documento previamente associado à guia.</param>
    /// <param name="competencia">Mês de apuração esperado.</param>
    /// <param name="valor">Valor total da guia.</param>
    /// <param name="emissao">Primeiro dia em que o pagamento pode ser aceito para essa versão da guia.</param>
    /// <param name="hoje">Limite superior para aceitar a data de arrecadação.</param>
    public static DateOnly? LerPagamento(
        string retorno, string documento, DateOnly competencia, decimal valor, DateOnly emissao, DateOnly hoje)
    {
        try
        {
            var envelope = JsonSerializer.Deserialize<Envelope>(retorno, Opcoes);
            if (envelope is not { Status: 200, Dados: { } dados } || valor <= 0)
            {
                return null;
            }

            var dataMinima = emissao > competencia ? emissao : competencia;
            var pagamentos = JsonSerializer.Deserialize<Pagamento?[]>(dados, Opcoes) ?? [];
            var datas = pagamentos
                .Where(pagamento => pagamento is
                {
                    Tipo.Codigo: "9" or "09",
                    PeriodoApuracao: { } periodo,
                    DataArrecadacao: { } data
                }
                    && pagamento.NumeroDocumento == documento
                    && pagamento.ValorTotal == valor
                    && DateOnly.FromDateTime(periodo.Date) == competencia
                    && DateOnly.FromDateTime(data.Date) >= dataMinima
                    && DateOnly.FromDateTime(data.Date) <= hoje
                    && pagamento.Desmembramentos?.Any(receita => receita?.ReceitaPrincipal?.Codigo == "151") == true)
                .Select(pagamento => DateOnly.FromDateTime(pagamento!.DataArrecadacao!.Value.Date))
                .Take(2)
                .ToArray();

            return datas.Length == 1 ? datas[0] : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static DateTimeOffset NoFusoDoExemplo(DateOnly data) =>
        new(data.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-3));

    private sealed record Envelope(int Status, string? Dados);

    private sealed record Pagamento(
        string? NumeroDocumento,
        CodigoPagtoweb? Tipo,
        DateTimeOffset? PeriodoApuracao,
        DateTimeOffset? DataArrecadacao,
        decimal? ValorTotal,
        Receita?[]? Desmembramentos);

    private sealed record Receita(CodigoPagtoweb? ReceitaPrincipal);

    private sealed record CodigoPagtoweb(string? Codigo);
}
