using System.Text.Json;

namespace Meio.Api.Ajuda;

internal static class CatalogoAjuda
{
    private static readonly Entrada[] Manuais = Ler();

    public static ManualAjuda[] Consultar(IEnumerable<string> publicos)
    {
        var permitidos = publicos.ToHashSet(StringComparer.Ordinal);
        return Manuais.Where(item => permitidos.Contains(item.Publico))
            .Select(item => item.Manual).ToArray();
    }

    private static Entrada[] Ler()
    {
        using var arquivo = typeof(CatalogoAjuda).Assembly.GetManifestResourceStream("Meio.Ajuda.Manuais.json")
            ?? throw new InvalidOperationException("Catálogo de manuais indisponível.");
        return JsonSerializer.Deserialize<Entrada[]>(arquivo, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("Catálogo de manuais inválido.");
    }

    private sealed record Entrada(string Publico, ManualAjuda Manual);
}

internal sealed record ManualAjuda(
    string Id, string Tela, string Tema, string Titulo, string Objetivo, string[] Passos,
    string Exemplo, string Resultado, string? Duvida, bool Teste);
