using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Validacoes.Mei;
using Meio.Domain.Entidade;

namespace Meio.Application.Servicos.Mei;

public sealed class ServicoNotasMei(
    IRepositorioDaEmpresa<Tomador> tomadores,
    IRepositorioDaEmpresa<ServicoPrestado> servicos,
    IRepositorioDaEmpresa<PedidoNotaFiscal> pedidos,
    IRepositorioDaEmpresa<AgendamentoNotaFiscal> agendamentos,
    IUnidadeDeTrabalho unidade,
    TimeProvider relogio)
{
    public async Task<ResultadoOperacao<Tomador>> CadastrarTomadorAsync(
        Guid empresaId,
        Guid usuarioId,
        string cnpj,
        string nome,
        string? codigoMunicipio,
        CancellationToken cancelamento)
    {
        cnpj = ValidadorCnpj.Normalizar(cnpj);
        if (!ValidadorCnpj.EhValido(cnpj) || string.IsNullOrWhiteSpace(nome)
            || (codigoMunicipio is not null && !ValidadorNotaMei.MunicipioValido(codigoMunicipio)))
        {
            return ResultadoOperacao<Tomador>.Erro(FalhaOperacao.Invalido, "Confira os dados do tomador.");
        }

        var tomador = new Tomador
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Cnpj = cnpj,
            Nome = nome.Trim(),
            CodigoMunicipio = codigoMunicipio
        };

        return await IncluirAsync(usuarioId, tomador, tomadores, cancelamento);
    }

    public async Task<ResultadoOperacao<ServicoPrestado>> CadastrarServicoAsync(
        Guid empresaId,
        Guid usuarioId,
        string nome,
        string codigoTributacao,
        string codigoMunicipio,
        decimal? valorPadrao,
        CancellationToken cancelamento)
    {
        if (string.IsNullOrWhiteSpace(nome) || !ValidadorNotaMei.TributacaoValida(codigoTributacao)
            || !ValidadorNotaMei.MunicipioValido(codigoMunicipio)
            || (valorPadrao is { } valor && !ValidadorNotaMei.ValorValido(valor)))
        {
            return ResultadoOperacao<ServicoPrestado>.Erro(FalhaOperacao.Invalido, "Confira os dados do serviço.");
        }

        var servico = new ServicoPrestado
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Nome = nome.Trim(),
            CodigoTributacaoNacional = codigoTributacao,
            CodigoMunicipio = codigoMunicipio,
            ValorPadrao = valorPadrao
        };

        return await IncluirAsync(usuarioId, servico, servicos, cancelamento);
    }

    public async Task<ResultadoOperacao<PedidoNotaFiscal>> RegistrarRascunhoAsync(
        Guid empresaId,
        Guid usuarioId,
        DadosPedidoNota dados,
        CancellationToken cancelamento)
    {
        if (!ValidadorNotaMei.ValorValido(dados.Valor) || string.IsNullOrWhiteSpace(dados.Descricao)
            || string.IsNullOrWhiteSpace(dados.ChaveIdempotencia)
            || dados.DataPrestacao > DateOnly.FromDateTime(relogio.GetUtcNow().UtcDateTime))
        {
            return ResultadoOperacao<PedidoNotaFiscal>.Erro(FalhaOperacao.Invalido, "Confira os dados da nota.");
        }

        var chave = dados.ChaveIdempotencia.Trim();
        var existente = await BuscarPedidoPorChaveAsync(empresaId, chave, cancelamento);
        if (existente is not null)
        {
            return CompararPedido(existente, dados);
        }

        var tomador = await tomadores.BuscarAsync(empresaId, dados.TomadorId, cancelamento);
        var servico = await servicos.BuscarAsync(empresaId, dados.ServicoId, cancelamento);
        if (tomador is null || servico is null || tomador.ArquivadoEm is not null || servico.ArquivadoEm is not null)
        {
            return ResultadoOperacao<PedidoNotaFiscal>.Erro(FalhaOperacao.NaoEncontrado, "Tomador ou serviço indisponível.");
        }

        var pedido = new PedidoNotaFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            TomadorId = tomador.Id,
            ServicoPrestadoId = servico.Id,
            ChaveIdempotencia = chave,
            DocumentoTomadorNaEmissao = tomador.Cnpj,
            NomeTomadorNaEmissao = tomador.Nome,
            DescricaoServicoNaEmissao = dados.Descricao.Trim(),
            CodigoTributacaoNacional = servico.CodigoTributacaoNacional,
            CodigoMunicipio = servico.CodigoMunicipio,
            Valor = dados.Valor,
            DataPrestacao = dados.DataPrestacao,
            Situacao = SituacaoPedidoNotaFiscal.Rascunho,
            SolicitadoEm = relogio.GetUtcNow()
        };

        var resultado = await IncluirAsync(usuarioId, pedido, pedidos, cancelamento);
        if (resultado.Falha != FalhaOperacao.Conflito)
        {
            return resultado;
        }

        existente = await BuscarPedidoPorChaveAsync(empresaId, chave, cancelamento);
        return existente is null ? resultado : CompararPedido(existente, dados);
    }

    public async Task<ResultadoOperacao<AgendamentoNotaFiscal>> CadastrarAgendamentoAsync(
        Guid empresaId,
        Guid usuarioId,
        Guid tomadorId,
        Guid servicoId,
        decimal valor,
        int? diaDoMes,
        CancellationToken cancelamento)
    {
        if (!ValidadorNotaMei.DiaAgendamentoValido(diaDoMes) || !ValidadorNotaMei.ValorValido(valor))
        {
            return ResultadoOperacao<AgendamentoNotaFiscal>.Erro(FalhaOperacao.Invalido, "Confira o valor e o dia mensal.");
        }

        var tomador = await tomadores.BuscarAsync(empresaId, tomadorId, cancelamento);
        var servico = await servicos.BuscarAsync(empresaId, servicoId, cancelamento);
        if (tomador is null || servico is null || tomador.ArquivadoEm is not null || servico.ArquivadoEm is not null)
        {
            return ResultadoOperacao<AgendamentoNotaFiscal>.Erro(
                FalhaOperacao.NaoEncontrado,
                "Tomador ou serviço indisponível.");
        }

        var agendamento = new AgendamentoNotaFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            TomadorId = tomadorId,
            ServicoPrestadoId = servicoId,
            Valor = valor,
            DiaDoMes = diaDoMes,
            AutorizadoPorUsuarioId = usuarioId,
            AutorizadoEm = relogio.GetUtcNow()
        };

        return await IncluirAsync(usuarioId, agendamento, agendamentos, cancelamento);
    }

    public async Task<ResultadoOperacao<AgendamentoNotaFiscal>> AlterarPausaAsync(
        Guid empresaId,
        Guid usuarioId,
        Guid id,
        bool pausar,
        CancellationToken cancelamento)
    {
        var agenda = await agendamentos.BuscarParaAlterarAsync(empresaId, id, cancelamento);
        if (agenda is null)
        {
            return ResultadoOperacao<AgendamentoNotaFiscal>.Erro(
                FalhaOperacao.NaoEncontrado,
                "Agendamento não encontrado.");
        }

        var agora = relogio.GetUtcNow();
        var estavaPausado = agenda.PausadoEm.HasValue;
        if (estavaPausado == pausar)
        {
            return ResultadoOperacao<AgendamentoNotaFiscal>.Sucesso(agenda);
        }

        agenda.AlterarPausa(pausar, agora);
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            RegistroId = agenda.Id,
            Acao = pausar ? "pausar" : "retomar",
            TipoRegistro = nameof(AgendamentoNotaFiscal),
            Resultado = "registrado",
            OcorridoEm = agora
        });

        return await unidade.SalvarAsync(cancelamento)
            ? ResultadoOperacao<AgendamentoNotaFiscal>.Sucesso(agenda)
            : ResultadoOperacao<AgendamentoNotaFiscal>.Erro(FalhaOperacao.Conflito, "O agendamento mudou.");
    }

    private async Task<ResultadoOperacao<TEntidade>> IncluirAsync<TEntidade>(
        Guid usuarioId,
        TEntidade entidade,
        IRepositorioDaEmpresa<TEntidade> repositorio,
        CancellationToken cancelamento)
        where TEntidade : class, IEntidadeDaEmpresa
    {
        repositorio.Adicionar(entidade);
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = entidade.EmpresaId,
            RegistroId = entidade.Id,
            Acao = "cadastrar",
            TipoRegistro = typeof(TEntidade).Name,
            Resultado = "registrado",
            OcorridoEm = relogio.GetUtcNow()
        });

        return await unidade.SalvarAsync(cancelamento)
            ? ResultadoOperacao<TEntidade>.Sucesso(entidade)
            : ResultadoOperacao<TEntidade>.Erro(FalhaOperacao.Conflito, "O cadastro já existe.");
    }

    private Task<PedidoNotaFiscal?> BuscarPedidoPorChaveAsync(
        Guid empresaId,
        string chave,
        CancellationToken cancelamento)
    {
        return pedidos.BuscarPrimeiroAsync(empresaId, item => item.ChaveIdempotencia == chave, cancelamento);
    }

    private static ResultadoOperacao<PedidoNotaFiscal> CompararPedido(PedidoNotaFiscal existente, DadosPedidoNota dados)
    {
        var equivalente = existente.TomadorId == dados.TomadorId
            && existente.ServicoPrestadoId == dados.ServicoId
            && existente.Valor == dados.Valor
            && existente.DataPrestacao == dados.DataPrestacao
            && existente.DescricaoServicoNaEmissao == dados.Descricao.Trim();

        return equivalente
            ? ResultadoOperacao<PedidoNotaFiscal>.Sucesso(existente)
            : ResultadoOperacao<PedidoNotaFiscal>.Erro(
                FalhaOperacao.Conflito,
                "A chave de idempotência pertence a outro pedido.");
    }
}

public sealed record DadosPedidoNota(
    Guid TomadorId,
    Guid ServicoId,
    string Descricao,
    decimal Valor,
    DateOnly DataPrestacao,
    string ChaveIdempotencia);
