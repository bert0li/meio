using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Validacoes.Mei;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;

namespace Meio.Application.Servicos.Mei;

public sealed class ServicoCadastroMei(
    IRepositorioCadastro cadastro,
    IUnidadeDeTrabalho unidade,
    RegrasFiscais regras,
    ConjuntoRegrasNegocio configuracao,
    TimeProvider relogio)
{
    public Task<IReadOnlyList<Empresa>> ListarEmpresasAsync(Guid usuarioId, CancellationToken cancelamento)
    {
        return cadastro.BuscarEmpresasAsync(usuarioId, RegimeFiscal.Mei, cancelamento);
    }

    public async Task<Triagem> RegistrarTriagemAsync(
        Guid usuarioId,
        DadosEmpresa dados,
        CancellationToken cancelamento)
    {
        var avaliacao = regras.AvaliarElegibilidade(dados);
        var triagem = new Triagem
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            RevisaoRegras = configuracao.Revisao,
            DadosAvaliados = dados,
            Pendencias = avaliacao.Pendencias.ToArray(),
            AvaliadaEm = relogio.GetUtcNow()
        };

        cadastro.AdicionarTriagem(triagem);
        if (!await unidade.SalvarAsync(cancelamento))
        {
            throw new InvalidOperationException("Não foi possível registrar a triagem.");
        }

        return triagem;
    }

    public async Task<ResultadoOperacao<Empresa>> CadastrarEmpresaAsync(
        Guid usuarioId,
        string cnpj,
        string razaoSocial,
        string? nomeFantasia,
        DateOnly dataAbertura,
        CancellationToken cancelamento,
        Guid? operadorId = null,
        string? referenciaVerificacao = null)
    {
        if (await cadastro.BuscarUsuarioAsync(usuarioId, cancelamento)
            is not { OperadorMei: false, EmailConfirmadoEm: not null })
        {
            return ResultadoOperacao<Empresa>.Erro(FalhaOperacao.NaoEncontrado, "Titular não encontrado.");
        }

        cnpj = ValidadorCnpj.Normalizar(cnpj);
        if (!ValidadorCnpj.EhValido(cnpj) || string.IsNullOrWhiteSpace(razaoSocial)
            || dataAbertura > DateOnly.FromDateTime(relogio.GetUtcNow().UtcDateTime))
        {
            return ResultadoOperacao<Empresa>.Erro(FalhaOperacao.Invalido, "Confira o CNPJ, a razão social e a abertura.");
        }

        var instante = relogio.GetUtcNow();
        var empresa = new Empresa
        {
            Id = Guid.NewGuid(),
            RegimeFiscal = RegimeFiscal.Mei,
            Cnpj = cnpj,
            RazaoSocial = razaoSocial.Trim(),
            NomeFantasia = nomeFantasia?.Trim(),
            DataAbertura = dataAbertura,
            CriadaEm = instante
        };

        cadastro.AdicionarEmpresa(empresa, new VinculoEmpresa
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresa.Id,
            VinculadoEm = instante
        });

        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = operadorId ?? usuarioId,
            EmpresaId = empresa.Id,
            RegistroId = empresa.Id,
            Acao = "cadastrar",
            TipoRegistro = nameof(Empresa),
            Resultado = "registrado",
            Motivo = referenciaVerificacao,
            OcorridoEm = instante
        });

        return await unidade.SalvarAsync(cancelamento)
            ? ResultadoOperacao<Empresa>.Sucesso(empresa)
            : ResultadoOperacao<Empresa>.Erro(FalhaOperacao.Conflito, "O cadastro já existe.");
    }
}
