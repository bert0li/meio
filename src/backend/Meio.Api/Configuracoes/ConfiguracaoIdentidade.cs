namespace Meio.Api.Configuracoes;

internal sealed class ConfiguracaoIdentidade
{
    public string Emissor => OrigemPublica + "/";

    public string Audiencia { get; init; } = "urn:meio:api";

    public string OrigemPublica { get; init; } = "https://localhost:5080";

    public string ChaveAssinatura { get; init; } = "";

    public int MinutosAcesso { get; init; } = 10;

    public int MinutosInatividade { get; init; } = 60;

    public int MinutosSessao { get; init; } = 480;

    public bool Valida(bool desenvolvimento)
    {
        var chave = new byte[ChaveAssinatura.Length];
        return Uri.TryCreate(OrigemPublica, UriKind.Absolute, out var origem)
            && origem.Scheme == Uri.UriSchemeHttps && origem.AbsolutePath == "/"
            && origem.Query.Length == 0 && origem.Fragment.Length == 0 && origem.UserInfo.Length == 0
            && !OrigemPublica.EndsWith('/')
            && Uri.TryCreate(Audiencia, UriKind.Absolute, out _)
            && (desenvolvimento || !origem.IsLoopback)
            && (desenvolvimento && ChaveAssinatura.Length == 0
                || Convert.TryFromBase64String(ChaveAssinatura, chave, out var tamanho) && tamanho >= 32)
            && MinutosAcesso is > 0 and <= 60
            && MinutosInatividade >= MinutosAcesso && MinutosSessao >= MinutosInatividade && MinutosSessao <= 1440;
    }
}
