using Meio.Domain.Entidade;

namespace Meio.Application.Dtos.Mei;

/// <summary>Autorização fiscal já registrada para a empresa.</summary>
public sealed record ProcuracaoPainelDto(
    FinalidadeAutorizacaoFiscal Finalidade, DateTimeOffset ConfirmadaEm, DateOnly? ValidaAte, DateTimeOffset? RevogadaEm);

/// <summary>Informações de consulta de um pedido e da nota resultante, quando disponível.</summary>
public sealed record NotaPainelDto(
    Guid Id, string Tomador, string Descricao, decimal Valor, DateOnly Prestacao, SituacaoPedidoNotaFiscal Situacao,
    DateTimeOffset SolicitadoEm, string? Numero, string? ChaveAcesso, Guid? DocumentoPdfId, Guid? DocumentoXmlId,
    bool Simulada, bool DataPrestacaoCorrigida);

/// <summary>Evento fiscal armazenado para consulta.</summary>
public sealed record EventoNotaPainelDto(TipoEventoNotaFiscal Tipo, DateTimeOffset RegistradoEm, string? Motivo);

/// <summary>Empresa e contato de titular vinculados à carteira.</summary>
public sealed record ClientePainelDto(Guid Id, string Cnpj, string RazaoSocial, DateOnly DataAbertura,
    string? Titular, string? Email);

/// <summary>Identificação da empresa e informações disponíveis no painel interno.</summary>
public sealed record FichaClientePainelDto(ClientePainelDto Cliente, int Notas, int AvisosPendentes,
    int Autorizacoes, int Chamados);

/// <summary>Guia vencida, já registrada e sem pagamento oficial identificado.</summary>
public sealed record DasAtrasadoPainelDto(string Empresa, string Cnpj, DateOnly Competencia, DateOnly Vencimento,
    decimal Valor);

/// <summary>Resumo de um pedido rejeitado pelo emissor.</summary>
public sealed record RejeicaoPainelDto(string Empresa, string Cnpj, string Tomador, DateOnly Prestacao, decimal Valor);

/// <summary>Encaminhamento para atendimento contábil com registro de consentimento.</summary>
public sealed record EncaminhamentoPainelDto(string Nome, string? Email, string Motivo, DateTimeOffset RegistradoEm,
    bool Autorizado);

/// <summary>Conta com atribuição interna já cadastrada.</summary>
public sealed record UsuarioInternoPainelDto(
    Guid Id, string Nome, string Email, DateTimeOffset? DesativadoEm, bool EhAdm, DateTimeOffset? EmailConfirmadoEm);

/// <summary>Dados para abrir um atendimento.</summary>
public sealed record AbrirChamadoMei(string Assunto, string Mensagem);

/// <summary>Texto que será acrescentado à conversa.</summary>
public sealed record ResponderChamadoMei(string Mensagem);

/// <summary>Nova situação definida pelo operador.</summary>
public sealed record AlterarSituacaoChamadoMei(SituacaoChamado Situacao);

/// <summary>Resumo de um atendimento.</summary>
public sealed record ChamadoMeiDto(Guid Id, string Assunto, DateTimeOffset AbertoEm, SituacaoChamado Situacao,
    Guid? ResponsavelId);

/// <summary>Mensagem apresentada ao titular e à equipe.</summary>
public sealed record MensagemChamadoMeiDto(string Texto, DateTimeOffset EnviadaEm, bool DaEquipe);

/// <summary>Atendimento e mensagens em ordem cronológica.</summary>
public sealed record ConversaChamadoMeiDto(ChamadoMeiDto Chamado, IReadOnlyList<MensagemChamadoMeiDto> Mensagens);

/// <summary>Foto dos dados já disponíveis para o ano e para o cadastro da empresa.</summary>
public sealed record ResumoPainelDto(int Ano, decimal ReceitaRegistrada, decimal? Limite, int AvisosPendentes,
    int Servicos, int ProcuracoesValidas, IReadOnlyList<NotaPainelDto> UltimasNotas);

/// <summary>Consentimento para pedir contato da equipe contábil.</summary>
public sealed record PedirEncaminhamentoMei(string Motivo, bool AutorizaContato);

/// <summary>Dados de um novo operador e sua permissão administrativa.</summary>
public sealed record CadastrarOperadorDto(string Nome, string Email, bool EhAdm);

/// <summary>Dados editáveis de um operador.</summary>
public sealed record EditarOperadorDto(string Nome, bool EhAdm);
