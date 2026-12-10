namespace Meio.Api.Seguranca;

internal sealed class ConfiguracaoAuth0
{
    public string Emissor { get; init; } = "";

    public string Audiencia { get; init; } = "";

    public string ClienteId { get; init; } = "";

    public string SegredoCliente { get; init; } = "";

    public string OrigemPublica { get; init; } = "";

    public int MinutosInatividade { get; init; } = 30;

    public int MinutosSessao { get; init; } = 480;

    public bool Valida()
    {
        return OrigemHttps(Emissor)
            && Emissor.EndsWith('/')
            && OrigemHttps(OrigemPublica)
            && !OrigemPublica.EndsWith('/')
            && Uri.TryCreate(Audiencia, UriKind.Absolute, out _)
            && !string.IsNullOrWhiteSpace(ClienteId)
            && Audiencia != ClienteId
            && !string.IsNullOrWhiteSpace(SegredoCliente)
            && MinutosInatividade > 0
            && MinutosSessao >= MinutosInatividade
            && MinutosSessao <= 1440;
    }

    private static bool OrigemHttps(string valor)
    {
        return Uri.TryCreate(valor, UriKind.Absolute, out var uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.AbsolutePath == "/"
            && uri.Query.Length == 0
            && uri.Fragment.Length == 0
            && uri.UserInfo.Length == 0;
    }
}
