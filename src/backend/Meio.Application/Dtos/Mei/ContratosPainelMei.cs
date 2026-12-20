using Meio.Domain.Entidade;
using Meio.Domain.Regras;

namespace Meio.Application.Dtos.Mei;

/// <summary>Autorização fiscal já registrada para a empresa.</summary>
public sealed record ProcuracaoPainelDto(
    FinalidadeAutorizacaoFiscal Finalidade, DateTimeOffset ConfirmadaEm, DateOnly? ValidaAte, DateTimeOffset? RevogadaEm,
    Guid? Id = null, string? Referencia = null);

/// <summary>Informações de consulta de um pedido e da nota resultante, quando disponível.</summary>
public sealed record NotaPainelDto(
    Guid Id, string Tomador, string Descricao, decimal Valor, DateOnly Prestacao, SituacaoPedidoNotaFiscal Situacao,
    DateTimeOffset SolicitadoEm, string? Numero, string? ChaveAcesso, Guid? DocumentoPdfId, Guid? DocumentoXmlId,
    bool Simulada, bool DataPrestacaoCorrigida, DateTimeOffset? EmitidaEm = null, DateTimeOffset? CanceladaEm = null,
    string? MotivoCancelamento = null, string? MotivoRejeicao = null);

/// <summary>Evento fiscal armazenado para consulta.</summary>
public sealed record EventoNotaPainelDto(TipoEventoNotaFiscal Tipo, DateTimeOffset RegistradoEm, string? Motivo);

/// <summary>Empresa e contato de titular vinculados à carteira.</summary>
public sealed record ClientePainelDto(Guid Id, string Cnpj, string RazaoSocial, DateOnly DataAbertura,
    string? Titular, string? Email);

/// <summary>Identificação da empresa e informações disponíveis no painel interno.</summary>
public sealed record FichaClientePainelDto(ClientePainelDto Cliente, int Notas, int AvisosPendentes,
    int Autorizacoes, int Chamados, FaturamentoClientePainelDto? Faturamento = null,
    IReadOnlyList<DasEmAbertoPainelDto>? DasEmAberto = null,
    IReadOnlyList<ProcuracaoPainelDto>? Procuracoes = null, int? EmpregadosDeclarados = null,
    IReadOnlyList<AvisoFichaPainelDto>? Avisos = null, DateOnly? DataBaixa = null, DateOnly? DataSaidaMei = null);

/// <summary>Faturado no ano, limite, percentual e faixa do cliente.</summary>
public sealed record FaturamentoClientePainelDto(int Ano, decimal Faturado, decimal? Limite, decimal? Percentual,
    FaixaFaturamento? Faixa);

/// <summary>Competência do DAS sem pagamento confirmado.</summary>
public sealed record DasEmAbertoPainelDto(DateOnly Competencia, DateOnly Vencimento, SituacaoDas Situacao,
    decimal? Valor);

/// <summary>Aviso pendente exibido na ficha do cliente.</summary>
public sealed record AvisoFichaPainelDto(Guid Id, string Codigo, string Mensagem, DateTimeOffset GeradoEm,
    GravidadeAviso Gravidade);

/// <summary>Cliente que aparece em uma fila de alerta da carteira.</summary>
public sealed record AlertaCarteiraPainelDto(Guid EmpresaId, string Empresa, string Cnpj, string Detalhe);

/// <summary>Guia vencida, já registrada e sem pagamento oficial identificado.</summary>
public sealed record DasAtrasadoPainelDto(string Empresa, string Cnpj, DateOnly Competencia, DateOnly Vencimento,
    decimal Valor, int DiasAtraso = 0);

/// <summary>Resumo de um pedido rejeitado pelo emissor.</summary>
public sealed record RejeicaoPainelDto(string Empresa, string Cnpj, string Tomador, DateOnly Prestacao, decimal Valor,
    string? Motivo = null);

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
    int Servicos, int ProcuracoesValidas, IReadOnlyList<NotaPainelDto> UltimasNotas, decimal? Percentual = null,
    FaixaFaturamento? Faixa = null, bool CoberturaCompleta = false, ProjecaoFaturamento? Projecao = null,
    string? MensagemExcesso = null);

/// <summary>Faturamento de um mês do ano, separado entre notas e demais receitas.</summary>
public sealed record FaturamentoMesDto(int Mes, decimal Notas, decimal OutrasReceitas);

/// <summary>Série mensal do faturamento registrado e o limite de referência do ano.</summary>
public sealed record FaturamentoMensalDto(int Ano, decimal? Limite, IReadOnlyList<FaturamentoMesDto> Meses,
    decimal SemMesDefinido);

/// <summary>Guia da competência anterior e situação do pagamento.</summary>
public sealed record DasMesPainelDto(DateOnly Competencia, decimal? Valor, DateOnly Vencimento,
    SituacaoDas Situacao, bool ProcuracaoValida);

/// <summary>Situação da declaração anual referente ao ano anterior.</summary>
public sealed record DeclaracaoPainelDto(int AnoReferencia, DateOnly Prazo, int DiasRestantes, bool Transmitida,
    decimal? FaturamentoDeclarado, decimal FaturamentoRegistrado, bool EmDestaque);

/// <summary>Quantidades e valores das notas do mês e do ano e pedidos que dependem do titular.</summary>
public sealed record NotasIndicadoresDto(int QuantidadeMes, decimal ValorMes, int QuantidadeAno, decimal ValorAno,
    int Rejeitadas, int AguardandoTitular);

/// <summary>Próximo envio previsto de uma nota agendada.</summary>
public sealed record ProximaNotaDto(DateOnly Data, string Tomador, decimal Valor, SituacaoAgendamentoNota Situacao,
    bool ReautorizacaoPendente);

/// <summary>Participação de um tomador no faturamento das notas do ano.</summary>
public sealed record TomadorParticipacaoDto(string Tomador, decimal Valor, decimal Percentual);

/// <summary>Situação da conta no Meio: convite ou assinatura e atraso da mensalidade.</summary>
public sealed record ContaPainelDto(bool ConviteAtivo, int? DiasAtraso, bool Aviso, bool Suspensao);

/// <summary>Indicadores fiscais e operacionais do painel do titular.</summary>
public sealed record IndicadoresTitularDto(DasMesPainelDto Das, DeclaracaoPainelDto? Declaracao,
    NotasIndicadoresDto Notas, ProximaNotaDto? ProximaNota, IReadOnlyList<TomadorParticipacaoDto> MaioresTomadores,
    ContaPainelDto Conta);

/// <summary>Contadores da carteira para a visão geral da operação.</summary>
public sealed record IndicadoresOperacaoDto(int ClientesNaCarteira, int SolicitacoesEmAnalise,
    int SolicitacoesComAjuste, int? DiasSolicitacaoMaisAntiga, int ClientesComDasVencido, int GuiasVencidas,
    int ClientesComNotaRejeitada, int NotasRejeitadas, int ChamadosAguardandoEquipe, int ChamadosAguardandoCliente,
    int EncaminhamentosAutorizados, int ClientesAPartirDe80PorCento = 0, int ClientesAcimaDoLimite = 0,
    int ProcuracoesVencidasOuPerto = 0, int DeclaracaoAnualPendente = 0, int ReceitasEmRevisao = 0);

/// <summary>Consentimento para pedir contato da equipe contábil.</summary>
public sealed record PedirEncaminhamentoMei(string Motivo, bool AutorizaContato);

/// <summary>Dados de um novo operador e sua permissão administrativa.</summary>
public sealed record CadastrarOperadorDto(string Nome, string Email, bool EhAdm);

/// <summary>Dados editáveis de um operador.</summary>
public sealed record EditarOperadorDto(string Nome, bool EhAdm);
