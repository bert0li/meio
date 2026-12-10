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

    public string? VersaoTermos
    {
        get;
        private set;
    }

    public DateTimeOffset? TermosAceitosEm
    {
        get;
        private set;
    }

    public DateTimeOffset? EmailConfirmadoEm
    {
        get;
        private set;
    }

    public string? EmissorIdentidade
    {
        get;
        init;
    }

    public string? SujeitoIdentidade
    {
        get;
        init;
    }

    public bool OperadorMei
    {
        get;
        private set;
    }

    public DateTimeOffset? SessoesRevogadasEm
    {
        get;
        private set;
    }

    public void ConfirmarEmail(DateTimeOffset confirmadoEm)
    {
        EmailConfirmadoEm ??= confirmadoEm;
    }

    public void AceitarTermos(string versao, DateTimeOffset instante)
    {
        VersaoTermos = versao;
        TermosAceitosEm = instante;
    }

    public void RegistrarSaida(DateTimeOffset instante)
    {
        SessoesRevogadasEm = instante;
    }
}
