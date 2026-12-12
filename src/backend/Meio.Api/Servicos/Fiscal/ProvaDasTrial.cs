using System.Globalization;
using System.Text.Json;
using Meio.Infrastructure.Integracoes.Das;

namespace Meio.Api.Servicos.Fiscal;

internal static class ProvaDasTrial
{
    public const string Comando = "testar-das-trial";

    public static async Task<int> ExecutarAsync(string[] argumentos)
    {
        var atualizacao = argumentos is ["atualizar", _];
        DateOnly? consolidacao = null;
        if (atualizacao && DateOnly.TryParseExact(argumentos[1], "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
        {
            consolidacao = data;
        }

        if (argumentos is not (["gerar"] or ["pagamentos"]) && consolidacao is null)
        {
            Console.Error.WriteLine("Uso: testar-das-trial gerar | atualizar AAAA-MM-DD | pagamentos");
            return 2;
        }

        using var transporte = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(20)
        };
        var cliente = new ClienteDasTrial(transporte);
        try
        {
            var dados = argumentos[0] == "pagamentos"
                ? await cliente.ConsultarPagamentosAsync(CancellationToken.None)
                : await cliente.GerarAsync(consolidacao, CancellationToken.None);
            Console.WriteLine($"Trial Serpro ({argumentos[0]}): {dados.GetArrayLength()} registro(s) fictício(s).");
            if (argumentos[0] != "pagamentos")
            {
                foreach (var guia in dados.EnumerateArray())
                {
                    if (guia.ValueKind == JsonValueKind.Object && guia.TryGetProperty("pdf", out var pdf)
                        && pdf.ValueKind == JsonValueKind.String && pdf.TryGetBytesFromBase64(out var bytes)
                        && bytes.AsSpan().StartsWith("%PDF-"u8))
                    {
                        Console.WriteLine("PDF fictício recebido.");
                    }
                }
            }

            return 0;
        }
        catch (Exception erro) when (erro is HttpRequestException or InvalidDataException or JsonException
            or OperationCanceledException)
        {
            var motivo = erro switch
            {
                HttpRequestException { StatusCode: { } codigo } => $"HTTP {(int)codigo}",
                InvalidDataException => erro.Message,
                JsonException => "resposta JSON inválida",
                OperationCanceledException => "tempo limite excedido",
                _ => "conexão indisponível"
            };
            Console.Error.WriteLine($"Trial Serpro ({argumentos[0]}): {motivo}.");
            return 1;
        }
    }
}
