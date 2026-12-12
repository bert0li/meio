using System.Text.Json;
using Meio.Api.Middleware;
using Meio.Api.Seguranca;
using Meio.Infrastructure.Integracoes.Das;

namespace Meio.Api.Rotas.Mei;

internal static class RotasDasTrial
{
    public static bool Habilitada(IHostEnvironment ambiente, IConfiguration configuracao) =>
        RotasDasSimulado.Habilitada(ambiente, configuracao)
        && configuracao.GetValue<bool>("Das:Trial:Habilitado");

    public static void MapearDasTrial(this WebApplication aplicacao)
    {
        var grupo = aplicacao.MapGroup("/api/mei/empresas/{empresaId:guid}/das-trial")
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .AddEndpointFilter<FiltroEmpresaMei>()
            .AddEndpointFilter<FiltroAtivacaoMei>()
            .WithTags("DAS no Trial do Serpro");

        grupo.MapPost("/guias", (ClienteDasTrial cliente, CancellationToken ct) =>
                ResponderAsync(async () => ProjetarGuias(await cliente.GerarAsync(null, ct)), ct))
            .WithSummary("Solicita o PDF fictício da competência de janeiro de 2019.")
            .Produces<GuiaDasTrialDto[]>().ProducesProblem(502).ProducesProblem(504);

        grupo.MapPost("/guias/atualizar", (ClienteDasTrial cliente, CancellationToken ct) =>
                ResponderAsync(async () => ProjetarGuias(
                    await cliente.GerarAsync(new DateOnly(2019, 3, 15), ct)), ct))
            .WithSummary("Solicita o PDF fictício com a data de consolidação de 15/03/2019.")
            .Produces<GuiaDasTrialDto[]>().ProducesProblem(502).ProducesProblem(504);

        grupo.MapPost("/pagamentos/consulta", (ClienteDasTrial cliente, CancellationToken ct) =>
                ResponderAsync(async () => ProjetarPagamentos(await cliente.ConsultarPagamentosAsync(ct)), ct))
            .WithSummary("Consulta os pagamentos fictícios no cenário PAGTOWEB.")
            .Produces<PagamentoDasTrialDto[]>().ProducesProblem(502).ProducesProblem(504);
    }

    private static async Task<IResult> ResponderAsync<T>(Func<Task<T>> executar, CancellationToken ct)
    {
        try
        {
            return TypedResults.Ok(await executar());
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return TypedResults.Problem("O Trial do Serpro não respondeu a tempo.", statusCode: 504);
        }
        catch (Exception erro) when (erro is HttpRequestException or InvalidDataException or JsonException)
        {
            return TypedResults.Problem("O Trial do Serpro não retornou um resultado utilizável.", statusCode: 502);
        }
    }

    private static GuiaDasTrialDto[] ProjetarGuias(JsonElement dados)
    {
        return dados.EnumerateArray().Select(guia =>
        {
            var detalhe = ObterCampo(guia, "detalhamento");
            var pdf = ObterCampo(guia, "pdf");
            if (pdf.ValueKind != JsonValueKind.String || !pdf.TryGetBytesFromBase64(out var bytes)
                || !bytes.AsSpan().StartsWith("%PDF-"u8))
            {
                throw new InvalidDataException("A demonstração retornou uma guia sem PDF válido.");
            }

            return new GuiaDasTrialDto(
                Texto(detalhe, "numeroDocumento"), Texto(detalhe, "periodoApuracao"),
                Texto(detalhe, "dataVencimento"), Texto(detalhe, "dataLimiteAcolhimento"), pdf.GetString()!);
        }).ToArray();
    }

    private static PagamentoDasTrialDto[] ProjetarPagamentos(JsonElement dados) =>
        dados.EnumerateArray().Select(item => new PagamentoDasTrialDto(
            Texto(item, "numeroDocumento"), Texto(ObterCampo(item, "tipo"), "descricaoAbreviada"),
            Texto(item, "dataArrecadacao"), Valor(item))).ToArray();

    private static JsonElement ObterCampo(JsonElement item, string nome) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(nome, out var valor) ? valor : default;

    private static string? Texto(JsonElement item, string nome)
    {
        var campo = ObterCampo(item, nome);
        return campo.ValueKind == JsonValueKind.String ? campo.GetString() : null;
    }

    private static decimal? Valor(JsonElement item)
    {
        var campo = ObterCampo(item, "valorTotal");
        return campo.ValueKind == JsonValueKind.Number && campo.TryGetDecimal(out var valor) ? valor : null;
    }
}

/// <summary>Campos da guia e PDF devolvidos pela demonstração do PGMEI.</summary>
internal sealed record GuiaDasTrialDto(
    string? Numero, string? Competencia, string? Vencimento, string? LimiteAcolhimento, string PdfBase64);

/// <summary>Dados de um pagamento de demonstração sem vínculo com competências do Meio.</summary>
internal sealed record PagamentoDasTrialDto(
    string? Numero, string? Tipo, string? DataArrecadacao, decimal? Valor);
