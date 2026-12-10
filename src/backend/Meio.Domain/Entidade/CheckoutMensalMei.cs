namespace Meio.Domain.Entidade;

public enum SituacaoCheckoutMensal
{
    Preparando,
    Pendente,
    Pago,
    Cancelado,
    Expirado
}

public sealed class CheckoutMensalMei : IEntidadeDaEmpresa
{
    public Guid Id
    {
        get; init;
    }
    public Guid EmpresaId
    {
        get; init;
    }
    public decimal Valor
    {
        get; init;
    }
    public DateTimeOffset CriadoEm
    {
        get; init;
    }
    public string? ReferenciaAsaas
    {
        get; set;
    }
    public string? Endereco
    {
        get; set;
    }
    public SituacaoCheckoutMensal Situacao
    {
        get; set;
    }
}
