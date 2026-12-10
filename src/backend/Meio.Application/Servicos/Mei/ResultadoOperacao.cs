namespace Meio.Application.Servicos.Mei;

public enum FalhaOperacao
{
    Nenhuma,
    Invalido,
    NaoEncontrado,
    Conflito,
    IntegracaoIndisponivel
}

public sealed record ResultadoOperacao<T>(T? Valor, FalhaOperacao Falha, string? Mensagem = null)
    where T : class
{
    public static ResultadoOperacao<T> Sucesso(T valor)
    {
        return new(valor, FalhaOperacao.Nenhuma);
    }

    public static ResultadoOperacao<T> Erro(FalhaOperacao falha, string mensagem)
    {
        return new(null, falha, mensagem);
    }
}
