namespace Meio.Domain.Entidade;

public enum SituacaoSolicitacaoEmpresa
{
    EmAnalise,
    AjusteSolicitado,
    Aprovada,
    Recusada
}

public sealed class SolicitacaoEmpresaMei
{
    public Guid Id
    {
        get; init;
    }
    public Guid UsuarioId
    {
        get; init;
    }
    public Guid TriagemId
    {
        get; set;
    }
    public Guid? EmpresaId
    {
        get; set;
    }
    public required string Cnpj
    {
        get; set;
    }
    public required string RazaoSocial
    {
        get; set;
    }
    public string? NomeFantasia
    {
        get; set;
    }
    public DateOnly DataAbertura
    {
        get; set;
    }
    public SituacaoSolicitacaoEmpresa Situacao
    {
        get; set;
    }
    public string? Motivo
    {
        get; set;
    }
    public DateTimeOffset AtualizadaEm
    {
        get; set;
    }
}
