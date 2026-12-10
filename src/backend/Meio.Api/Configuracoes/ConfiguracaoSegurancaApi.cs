namespace Meio.Api.Configuracoes;

internal sealed class ConfiguracaoSegurancaApi
{
    public string[] OrigensCorsPermitidas { get; init; } = [];

    public int RequisicoesApiPorMinuto { get; init; } = 180;

    public int RequisicoesOperacaoPorMinuto { get; init; } = 60;

    public int RequisicoesLoginPorMinuto { get; init; } = 20;

    public int RequisicoesSaudePorMinuto { get; init; } = 60;

    public bool Valida()
    {
        return OrigensCorsPermitidas.All(EhOrigemHttps)
            && RequisicoesApiPorMinuto is > 0 and <= 10000
            && RequisicoesOperacaoPorMinuto is > 0 and <= 10000
            && RequisicoesLoginPorMinuto is > 0 and <= 10000
            && RequisicoesSaudePorMinuto is > 0 and <= 10000;
    }

    private static bool EhOrigemHttps(string origem)
    {
        return Uri.TryCreate(origem, UriKind.Absolute, out var uri)
            && !origem.Contains('*')
            && uri.Scheme == Uri.UriSchemeHttps
            && uri.HostNameType is UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6
            && uri.UserInfo.Length == 0
            && origem.Equals(uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
    }
}
