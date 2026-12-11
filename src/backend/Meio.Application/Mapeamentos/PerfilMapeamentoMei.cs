using AutoMapper;
using Meio.Application.Dtos.Acesso;
using Meio.Application.Dtos.Mei;
using Meio.Application.Servicos.Mei;
using Meio.Domain.Entidade;

namespace Meio.Application.Mapeamentos;

/// <summary>Converte entidades persistidas em contratos da API.</summary>
public sealed class PerfilMapeamentoMei : Profile
{
    /// <summary>Configura os mapas unidirecionais do domínio para os DTOs.</summary>
    public PerfilMapeamentoMei()
    {
        CreateMap<Usuario, ContaAcessoDto>()
            .ForMember(item => item.TermosVigentes, opcoes => opcoes.Ignore());
        CreateMap<Empresa, EmpresaMeiDto>();
        CreateMap<Convite, ConviteMeiDto>();
        CreateMap<Tomador, TomadorMeiDto>();
        CreateMap<ServicoPrestado, ServicoMeiDto>();
        CreateMap<PedidoNotaFiscal, PedidoNotaMeiDto>();
        CreateMap<AgendamentoNotaFiscal, AgendamentoMeiDto>();
        CreateMap<Triagem, TriagemMeiDto>();
        CreateMap<NotaFiscal, NotaMeiDto>();
        CreateMap<GuiaDas, GuiaDasDto>();
        CreateMap<PagamentoDas, PagamentoDasDto>();
        CreateMap<Assinatura, AssinaturaMeiDto>();
        CreateMap<CobrancaAssinatura, CobrancaMeiDto>();
        CreateMap<Documento, DocumentoMeiDto>();
        CreateMap<Aviso, AvisoMeiDto>();
        CreateMap<LancamentoReceita, ReceitaMeiDto>();
        CreateMap<DeclaracaoAnual, DeclaracaoMeiDto>();
        CreateMap<ResumoDas, ResumoDasDto>()
            .ForCtorParam(nameof(ResumoDasDto.MesReferencia), opcoes =>
                opcoes.MapFrom(origem => origem.Competencia.MesReferencia))
            .ForCtorParam(nameof(ResumoDasDto.Situacao), opcoes =>
                opcoes.MapFrom(origem => origem.Avaliacao.Situacao))
            .ForCtorParam(nameof(ResumoDasDto.VencimentoNominal), opcoes =>
                opcoes.MapFrom(origem => origem.Avaliacao.VencimentoNominal));
    }
}
