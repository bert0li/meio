namespace Meio.Api.Configuracoes;

internal sealed class ConfiguracaoOperadoresIniciais
{
    public const string Secao = "OperadoresIniciais";

    public bool Habilitado
    {
        get;
        init;
    }

    public ContaOperadorInicial Administrador { get; init; } = new();

    public string? SenhaDesenvolvimento
    {
        get;
        init;
    }
}

internal sealed class ContaOperadorInicial
{
    public string Nome { get; init; } = "";
    public string Email { get; init; } = "";
}
