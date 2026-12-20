using System.ComponentModel.DataAnnotations;
using Meio.Domain.Entidade;

namespace Meio.Application.Dtos.Mei;

/// <summary>Dados do titular para pedir o cadastro de uma empresa.</summary>
public sealed record PedidoCadastroMei(
    [Required, StringLength(18)] string Cnpj,
    [Required, StringLength(200)] string RazaoSocial,
    [StringLength(200)] string? NomeFantasia,
    DateOnly DataAbertura,
    bool CnpjAtivo,
    bool EnquadradaComoMei,
    bool EmpresariaIndividual,
    bool OcupacaoPermitida,
    bool AtendePessoasFisicas,
    bool ParticipaDeOutraEmpresa,
    [Range(1, 999)] int Estabelecimentos,
    [Range(0, 999)] int Empregados,
    [Range(0, 1_000_000_000_000)] decimal FaturamentoProjetado,
    bool Startup = false,
    bool CessaoOuLocacaoMaoDeObra = false,
    bool SubordinacaoClienteUnico = false,
    bool? EmpregadosSoPisoOuMinimo = null,
    [Range(0, 1_000_000_000_000)] decimal? ReceitaAnoAnterior = null,
    decimal[]? FaturamentoMensalAno = null);

/// <summary>Limites usados para conferir a triagem, exibidos ao lado das pendências.</summary>
public sealed record LimitesTriagemMeiDto(int Ano, decimal? LimiteAno, decimal FaturadoNoAno, int? MaximoEmpregados,
    int? AnoAnterior, decimal? LimiteAnoAnterior, string? TransicaoDe2026);

/// <summary>Decisão do operador sobre a solicitação.</summary>
public sealed record DecisaoCadastroMei(
    SituacaoSolicitacaoEmpresa Situacao,
    [StringLength(500)] string? Motivo = null,
    [StringLength(255)] string? ReferenciaVerificacao = null,
    AnexoMei? ComprovanteInscricaoCnpj = null,
    AnexoMei? ConsultaOptante = null);

/// <summary>Arquivo enviado em base64 (recibo, comprovante de inscrição, consulta de optante).</summary>
public sealed record AnexoMei(string Nome, string Tipo, string ConteudoBase64);

/// <summary>Situação e detalhes da solicitação acessíveis ao titular e ao operador autorizado.</summary>
public sealed record SolicitacaoMeiDto(
    Guid Id, Guid? EmpresaId, string NomeTitular, string Cnpj, string RazaoSocial, string? NomeFantasia,
    DateOnly DataAbertura, SituacaoSolicitacaoEmpresa Situacao, string? Motivo,
    DateTimeOffset AtualizadaEm, TriagemMeiDto Triagem, PedidoCadastroMei Dados,
    LimitesTriagemMeiDto? Limites = null);

/// <summary>Dados editáveis de um tomador cadastrado.</summary>
public sealed record EdicaoTomadorMei(
    [Required, StringLength(200)] string Nome,
    [StringLength(7)] string? CodigoMunicipio = null,
    [StringLength(254)] string? Email = null,
    [StringLength(20)] string? Telefone = null,
    [StringLength(500)] string? Endereco = null,
    [StringLength(1000)] string? Observacao = null);

/// <summary>Estado de ativação e link para continuar um checkout pendente.</summary>
public sealed record AtivacaoMeiDto(
    bool Ativo, Guid? ConviteDisponivelId, SituacaoCheckoutMensal? SituacaoCheckout,
    string? EnderecoCheckout, decimal ValorMensal, bool CheckoutDisponivel);
