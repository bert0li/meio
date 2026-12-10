namespace Meio.Domain.Entidade;

/// <summary>Empresa que delimita o acesso aos seus dados.</summary>
public sealed class Empresa
{
    public required Guid Id
    {
        get;
        init;
    }

    public required RegimeFiscal RegimeFiscal
    {
        get;
        init;
    }

    public required string Cnpj
    {
        get;
        init;
    }

    public required string RazaoSocial
    {
        get;
        init;
    }

    public string? NomeFantasia
    {
        get;
        init;
    }

    public required DateOnly DataAbertura
    {
        get;
        init;
    }

    public required DateTimeOffset CriadaEm
    {
        get;
        init;
    }
}

/// <summary>Regime tributário que determina os casos de uso disponíveis para a empresa.</summary>
public enum RegimeFiscal
{
    Mei = 1
}
