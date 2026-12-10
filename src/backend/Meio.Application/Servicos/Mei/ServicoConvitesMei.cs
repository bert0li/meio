using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;

namespace Meio.Application.Servicos.Mei;

public sealed class ServicoConvitesMei(
    IRepositorioCadastro cadastro,
    IRepositorioDaEmpresa<Convite> convites,
    IUnidadeDeTrabalho unidade,
    TimeProvider relogio)
{
    public async Task<ResultadoOperacao<Convite>> EmitirAsync(
        Guid empresaId,
        Guid operadorId,
        DateTimeOffset? expiraEm,
        CancellationToken cancelamento)
    {
        if (await cadastro.BuscarEmpresaAsync(empresaId, RegimeFiscal.Mei, cancelamento) is null)
        {
            return ResultadoOperacao<Convite>.Erro(FalhaOperacao.NaoEncontrado, "Empresa não encontrada.");
        }

        var agora = relogio.GetUtcNow();
        if (expiraEm <= agora)
        {
            return ResultadoOperacao<Convite>.Erro(FalhaOperacao.Invalido, "A expiração deve estar no futuro.");
        }

        var convite = new Convite
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            EmitidoPorUsuarioId = operadorId,
            EmitidoEm = agora,
            ExpiraEm = expiraEm
        };

        convites.Adicionar(convite);
        RegistrarAuditoria(convite, operadorId, "emitir-convite", agora);
        return await unidade.SalvarAsync(cancelamento)
            ? ResultadoOperacao<Convite>.Sucesso(convite)
            : ResultadoOperacao<Convite>.Erro(FalhaOperacao.Conflito, "Não foi possível criar o convite.");
    }

    public async Task<ResultadoOperacao<Convite>> AceitarAsync(
        Guid empresaId,
        Guid usuarioId,
        Guid id,
        CancellationToken cancelamento)
    {
        var convite = await convites.BuscarParaAlterarAsync(empresaId, id, cancelamento);
        if (convite is null)
        {
            return ResultadoOperacao<Convite>.Erro(FalhaOperacao.NaoEncontrado, "Convite não encontrado.");
        }

        var agora = relogio.GetUtcNow();
        if (!convite.PodeAceitar(agora))
        {
            return ResultadoOperacao<Convite>.Erro(FalhaOperacao.Conflito, "O convite está indisponível.");
        }

        if (convite.AceitoEm.HasValue)
        {
            return ResultadoOperacao<Convite>.Sucesso(convite);
        }

        convite.Aceitar(agora);
        RegistrarAuditoria(convite, usuarioId, "aceitar-convite", agora);
        return await unidade.SalvarAsync(cancelamento)
            ? ResultadoOperacao<Convite>.Sucesso(convite)
            : ResultadoOperacao<Convite>.Erro(FalhaOperacao.Conflito, "Não foi possível aceitar o convite.");
    }

    private void RegistrarAuditoria(Convite convite, Guid usuarioId, string acao, DateTimeOffset agora)
    {
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            EmpresaId = convite.EmpresaId,
            UsuarioId = usuarioId,
            RegistroId = convite.Id,
            TipoRegistro = nameof(Convite),
            Acao = acao,
            Resultado = "registrado",
            OcorridoEm = agora
        });
    }
}
