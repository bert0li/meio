using System.ComponentModel.DataAnnotations;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;

namespace Meio.Application.Dtos.Mei;

/// <summary>Dados cadastrais informados pelo usuário.</summary>
public sealed record RequisicaoEmpresaMei(
    [Required, StringLength(18)] string Cnpj,
    [Required, StringLength(200)] string RazaoSocial,
    [StringLength(200)] string? NomeFantasia,
    DateOnly DataAbertura);

/// <summary>Dados do tomador de serviço no recorte B2B.</summary>
public sealed record RequisicaoTomadorMei(
    [Required, StringLength(18)] string Cnpj,
    [Required, StringLength(200)] string Nome,
    [StringLength(7)] string? CodigoMunicipio,
    [StringLength(254)] string? Email = null,
    [StringLength(20)] string? Telefone = null,
    [StringLength(500)] string? Endereco = null,
    [StringLength(1000)] string? Observacao = null);

/// <summary>Dados do serviço oferecido pelo MEI.</summary>
public sealed record RequisicaoServicoMei(
    [Required, StringLength(40)] string Nome,
    [Required, StringLength(6)] string CodigoTributacaoNacional,
    [Required, StringLength(7)] string CodigoMunicipio,
    decimal? ValorPadrao,
    [StringLength(1000)] string? Descricao = null);

/// <summary>Dados da prestação para registrar um rascunho de NFS-e.</summary>
public sealed record RequisicaoPedidoNotaMei(
    Guid TomadorId,
    Guid ServicoPrestadoId,
    [Required, StringLength(1000)] string Descricao,
    decimal Valor,
    DateOnly DataPrestacao,
    [Required, StringLength(100)] string ChaveIdempotencia,
    bool ConfirmaMesAnterior = false);

/// <summary>Dados da programação mensal de NFS-e.</summary>
public sealed record RequisicaoAgendamentoMei(
    Guid TomadorId,
    Guid ServicoPrestadoId,
    decimal Valor,
    [Range(1, 28)] int? DiaDoMes = null,
    Guid? IdentificadorPedido = null);

/// <summary>Cadastro básico da empresa.</summary>
public sealed record EmpresaMeiDto(
    Guid Id,
    string Cnpj,
    string RazaoSocial,
    string? NomeFantasia,
    DateOnly DataAbertura,
    RegimeFiscal RegimeFiscal);

/// <summary>Resumo de um tomador da empresa.</summary>
public sealed record TomadorMeiDto(Guid Id, string Cnpj, string Nome, string? CodigoMunicipio,
    string? Email, string? Telefone, string? Endereco, string? Observacao);

/// <summary>Identificação do tomador para seleção no formulário de nota.</summary>
public sealed record TomadorPreparacaoNotaDto(Guid Id, string Nome, string Cnpj);

/// <summary>Serviço disponível no catálogo da empresa.</summary>
public sealed record ServicoMeiDto(
    Guid Id,
    string Nome,
    string CodigoTributacaoNacional,
    string CodigoMunicipio,
    decimal? ValorPadrao,
    string? Descricao);

/// <summary>Andamento de um pedido de nota fiscal.</summary>
public sealed record PedidoNotaMeiDto(
    Guid Id,
    Guid TomadorId,
    Guid ServicoPrestadoId,
    string DescricaoServicoNaEmissao,
    decimal Valor,
    DateOnly DataPrestacao,
    SituacaoPedidoNotaFiscal Situacao,
    bool Simulada);

/// <summary>Programação mensal de uma nota.</summary>
public sealed record AgendamentoMeiDto(
    Guid Id,
    Guid TomadorId,
    Guid ServicoPrestadoId,
    decimal Valor,
    int? DiaDoMes,
    DateTimeOffset? PausadoEm,
    ProgramacaoPrestacao? RegraPrestacao,
    int? DiaPrestacao,
    DateOnly? InicioSimulacao,
    bool ReautorizacaoPendente,
    Guid Revisao);

/// <summary>Resultado registrado de uma triagem.</summary>
public sealed record TriagemMeiDto(
    Guid Id,
    string RevisaoRegras,
    IReadOnlyList<PendenciaElegibilidade> Pendencias,
    DateTimeOffset AvaliadaEm);

/// <summary>Dados públicos de uma nota autorizada para seu titular.</summary>
public sealed record NotaMeiDto(
    Guid Id,
    Guid PedidoNotaFiscalId,
    string Numero,
    string ChaveAcesso,
    DateTimeOffset AutorizadaEm,
    bool Simulada);

/// <summary>Dados de uma guia oficial do DAS.</summary>
public sealed record GuiaDasDto(Guid Id, decimal Valor, DateOnly Vencimento, string? LinhaDigitavel);

/// <summary>Dados de um pagamento oficialmente identificado.</summary>
public sealed record PagamentoDasDto(Guid Id, decimal ValorPago, DateOnly DataPagamento);

/// <summary>Andamento de uma competência do DAS.</summary>
public sealed record ResumoDasDto(
    DateOnly MesReferencia,
    SituacaoDas Situacao,
    DateOnly VencimentoNominal,
    GuiaDasDto? Guia,
    PagamentoDasDto? Pagamento);

/// <summary>Situação contratual da assinatura.</summary>
public sealed record AssinaturaMeiDto(Guid Id, DateTimeOffset CriadaEm, DateTimeOffset? AtivadaEm, DateTimeOffset? CanceladaEm);

/// <summary>Situação de uma cobrança da assinatura.</summary>
public sealed record CobrancaMeiDto(
    Guid Id,
    Guid AssinaturaId,
    decimal Valor,
    DateOnly Vencimento,
    SituacaoPagamentoAssinatura SituacaoPagamento);

/// <summary>Metadados disponíveis ao titular do documento.</summary>
public sealed record DocumentoMeiDto(Guid Id, string NomeArquivo, string TipoConteudo, DateTimeOffset GuardadoEm);

/// <summary>Aviso apresentado à empresa.</summary>
public sealed record AvisoMeiDto(
    Guid Id,
    string Codigo,
    string Mensagem,
    DateTimeOffset GeradoEm,
    DateTimeOffset? ResolvidoEm,
    GravidadeAviso Gravidade = GravidadeAviso.Informativo,
    string? Atalho = null);

/// <summary>Lançamento que compõe a apuração de receitas.</summary>
public sealed record ReceitaMeiDto(
    Guid Id,
    Guid? NotaFiscalId,
    OrigemReceita Origem,
    decimal Valor,
    DateOnly InicioPeriodo,
    DateOnly FimPeriodo);

/// <summary>Registro da declaração anual.</summary>
public sealed record DeclaracaoMeiDto(
    Guid Id,
    int AnoReferencia,
    decimal FaturamentoDeclarado,
    bool TeveEmpregado,
    DateTimeOffset? TransmitidaEm);


/// <summary>Comando de pausa ou retomada da programação de notas.</summary>
public sealed record RequisicaoPausaAgendamentoMei(bool Pausar);

/// <summary>Dados da concessão de um convite por operador autorizado.</summary>
public sealed record RequisicaoConviteMei(DateTimeOffset? ExpiraEm = null);

/// <summary>Convite de acesso gratuito destinado à empresa.</summary>
public sealed record ConviteMeiDto(Guid Id, DateTimeOffset EmitidoEm, DateTimeOffset? AceitoEm, DateTimeOffset? ExpiraEm);


/// <summary>Cadastro feito pelo operador após verificar a titularidade da empresa.</summary>
public sealed record RequisicaoEmpresaVerificadaMei(
    Guid TitularId,
    [Required, StringLength(18)] string Cnpj,
    [Required, StringLength(200)] string RazaoSocial,
    [StringLength(200)] string? NomeFantasia,
    DateOnly DataAbertura,
    [Required, StringLength(250)] string ReferenciaVerificacao);
