namespace Meio.Domain.Entidade;

/// <summary>Conta de uma pessoa que acessa o Meio.</summary>
public sealed class Usuario
{
    public required Guid Id
    {
        get;
        init;
    }

    public required string Nome
    {
        get;
        init;
    }

    public required string Email
    {
        get;
        init;
    }

    public required DateTimeOffset CriadoEm
    {
        get;
        init;
    }

    public DateTimeOffset? DesativadoEm
    {
        get;
        init;
    }
    public required string VersaoTermos
    {
        get;
        init;
    }

    public required DateTimeOffset TermosAceitosEm
    {
        get;
        init;
    }

    public DateTimeOffset? EmailConfirmadoEm
    {
        get;
        private set;
    }

    public void ConfirmarEmail(DateTimeOffset confirmadoEm)
    {
        EmailConfirmadoEm ??= confirmadoEm;
    }
}
