namespace Meio.Domain.Entidade;

/// <summary>Conta de uma pessoa que acessa o Meio.</summary>
public sealed class Usuario
{
    public required Guid Id
    {
        get;
        init;
    }

    private string nome = "";

    public required string Nome
    {
        get => nome;
        init => nome = value;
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
        private set;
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
        init;
    }

    /// <summary>Indica se o operador tem permissão de administração.</summary>
    public bool EhAdm
    {
        get; private set;
    }

    /// <summary>Atualiza o nome e a permissão administrativa do operador.</summary>
    public void AtualizarOperador(string nome, bool ehAdm)
    {
        this.nome = nome;
        EhAdm = ehAdm;
    }

    /// <summary>Inativa o acesso e registra a revogação das sessões.</summary>
    public void Inativar(DateTimeOffset instante)
    {
        DesativadoEm = instante;
        RegistrarSaida(instante);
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
