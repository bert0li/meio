namespace Meio.Api.Configuracoes;

internal sealed class ConfiguracaoPlanoMensal
{
    public decimal ValorMensal { get; init; } = 39.90m;
}

internal sealed class ConfiguracaoAsaas
{
    public bool Sandbox { get; init; } = true;
    public string ChaveApi { get; init; } = "";
    public string TokenWebhook { get; init; } = "";
    public string OrigemRetorno { get; init; } = "";

    public bool Habilitado => ChaveApi.Length > 0;

    public bool Valida()
    {
        return !Habilitado || TokenWebhook.Length >= 32
            && Uri.TryCreate(OrigemRetorno, UriKind.Absolute, out var origem)
            && origem.Scheme == Uri.UriSchemeHttps && origem.AbsolutePath == "/"
            && origem.UserInfo.Length == 0 && origem.Query.Length == 0 && origem.Fragment.Length == 0
            && !origem.IsLoopback;
    }
}
