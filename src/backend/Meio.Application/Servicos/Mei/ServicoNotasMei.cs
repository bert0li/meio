using System.ComponentModel.DataAnnotations;
using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Validacoes.Mei;
using Meio.Domain.Entidade;

namespace Meio.Application.Servicos.Mei;

public sealed class ServicoNotasMei(
    IRepositorioDaEmpresa<Tomador> tomadores,
    IRepositorioDaEmpresa<ServicoPrestado> servicos,
    IRepositorioDaEmpresa<PedidoNotaFiscal> pedidos,
    IRepositorioDaEmpresa<AgendamentoNotaFiscal> agendamentos,
    IRepositorioDaEmpresa<DeclaracaoAnual> declaracoes,
    IUnidadeDeTrabalho unidade,
    TimeProvider relogio)
{
    private static readonly TimeZoneInfo FusoBrasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public async Task<ResultadoOperacao<Tomador>> CadastrarTomadorAsync(
        Guid empresaId,
        Guid usuarioId,
        string cnpj,
        string nome,
        string? codigoMunicipio,
        CancellationToken cancelamento,
        string? email = null, string? telefone = null, string? endereco = null, string? observacao = null)
    {
        cnpj = ValidadorCnpj.Normalizar(cnpj);
        if (!ValidadorCnpj.EhValido(cnpj) || !DadosTomadorValidos(nome, codigoMunicipio)
            || !ContatoValido(email, telefone, endereco, observacao))
        {
            return ResultadoOperacao<Tomador>.Erro(FalhaOperacao.Invalido, "Confira os dados do tomador.");
        }

        var tomador = new Tomador
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Cnpj = cnpj,
            Nome = nome.Trim(),
            CodigoMunicipio = codigoMunicipio,
            Email = Normalizar(email),
            Telefone = Normalizar(telefone),
            Endereco = Normalizar(endereco),
            Observacao = Normalizar(observacao)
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
        CancellationToken cancelamento, string? descricao = null)
    {
        if (!DadosServicoValidos(nome, codigoTributacao, codigoMunicipio, valorPadrao) || descricao?.Length > 1000)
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
            ValorPadrao = valorPadrao,
            Descricao = Normalizar(descricao)
        };

        return await IncluirAsync(usuarioId, servico, servicos, cancelamento);
    }

    public async Task<ResultadoOperacao<Tomador>> EditarTomadorAsync(
        Guid empresaId, Guid usuarioId, Guid id, string nome, string? codigoMunicipio,
        CancellationToken cancelamento,
        string? email = null, string? telefone = null, string? endereco = null, string? observacao = null)
    {
        if (!DadosTomadorValidos(nome, codigoMunicipio)
            || !ContatoValido(email, telefone, endereco, observacao))
        {
            return ResultadoOperacao<Tomador>.Erro(FalhaOperacao.Invalido, "Confira os dados do tomador.");
        }

        var tomador = await tomadores.BuscarParaAlterarAsync(empresaId, id, cancelamento);
        if (tomador is null || tomador.ArquivadoEm is not null)
        {
            return ResultadoOperacao<Tomador>.Erro(FalhaOperacao.NaoEncontrado, "Tomador não encontrado.");
        }

        tomador.Nome = nome.Trim();
        tomador.CodigoMunicipio = codigoMunicipio;
        tomador.Email = email is null ? tomador.Email : Normalizar(email);
        tomador.Telefone = telefone is null ? tomador.Telefone : Normalizar(telefone);
        tomador.Endereco = endereco is null ? tomador.Endereco : Normalizar(endereco);
        tomador.Observacao = observacao is null ? tomador.Observacao : Normalizar(observacao);
        return await SalvarCadastroAsync(usuarioId, tomador, "editar", cancelamento);
    }

    public async Task<ResultadoOperacao<ServicoPrestado>> EditarServicoAsync(
        Guid empresaId, Guid usuarioId, Guid id, string nome, string codigoTributacao, string codigoMunicipio,
        decimal? valorPadrao, CancellationToken cancelamento, string? descricao = null)
    {
        if (!DadosServicoValidos(nome, codigoTributacao, codigoMunicipio, valorPadrao) || descricao?.Length > 1000)
        {
            return ResultadoOperacao<ServicoPrestado>.Erro(FalhaOperacao.Invalido, "Confira os dados do serviço.");
        }

        var servico = await servicos.BuscarParaAlterarAsync(empresaId, id, cancelamento);
        if (servico is null || servico.ArquivadoEm is not null)
        {
            return ResultadoOperacao<ServicoPrestado>.Erro(FalhaOperacao.NaoEncontrado, "Serviço não encontrado.");
        }

        servico.Nome = nome.Trim();
        servico.CodigoTributacaoNacional = codigoTributacao;
        servico.CodigoMunicipio = codigoMunicipio;
        servico.ValorPadrao = valorPadrao;
        servico.Descricao = descricao is null ? servico.Descricao : Normalizar(descricao);
        return await SalvarCadastroAsync(usuarioId, servico, "editar", cancelamento);
    }

    private static string? Normalizar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static bool ContatoValido(string? email, string? telefone, string? endereco, string? observacao) =>
        (string.IsNullOrWhiteSpace(email) || (email.Length <= 254 && new EmailAddressAttribute().IsValid(email.Trim())))
        && telefone?.Length is null or <= 20 && endereco?.Length is null or <= 500
        && observacao?.Length is null or <= 1000;

    private static bool DadosTomadorValidos(string nome, string? codigoMunicipio)
    {
        return !string.IsNullOrWhiteSpace(nome)
            && (codigoMunicipio is null || ValidadorNotaMei.MunicipioValido(codigoMunicipio));
    }

    private static bool DadosServicoValidos(
        string nome, string codigoTributacao, string codigoMunicipio, decimal? valorPadrao)
    {
        return !string.IsNullOrWhiteSpace(nome) && ValidadorNotaMei.TributacaoValida(codigoTributacao)
            && ValidadorNotaMei.MunicipioValido(codigoMunicipio)
            && (valorPadrao is null || ValidadorNotaMei.ValorValido(valorPadrao.Value));
    }

    public async Task<ResultadoOperacao<PedidoNotaFiscal>> RegistrarRascunhoAsync(
        Guid empresaId,
        Guid usuarioId,
        DadosPedidoNota dados,
        CancellationToken cancelamento)
    {
        var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), FusoBrasil).DateTime);
        if (!ValidadorNotaMei.ValorValido(dados.Valor) || string.IsNullOrWhiteSpace(dados.Descricao)
            || string.IsNullOrWhiteSpace(dados.ChaveIdempotencia)
            || dados.DataPrestacao == default || dados.DataPrestacao > hoje)
        {
            return ResultadoOperacao<PedidoNotaFiscal>.Erro(FalhaOperacao.Invalido, "Confira os dados da nota.");
        }

        var bloqueio = await ConferirDataPrestacaoAsync(empresaId, dados.DataPrestacao, hoje,
            dados.ConfirmaMesAnterior, cancelamento);
        if (bloqueio is not null)
        {
            return ResultadoOperacao<PedidoNotaFiscal>.Erro(FalhaOperacao.Invalido, bloqueio);
        }

        var chave = dados.ChaveIdempotencia.Trim();
        if (chave.StartsWith("nfse-sim:", StringComparison.OrdinalIgnoreCase))
        {
            return ResultadoOperacao<PedidoNotaFiscal>.Erro(
                FalhaOperacao.Invalido,
                "Use uma chave de idempotência própria para o rascunho.");
        }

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

    public const string TextoMesAnterior =
        "Esta nota é de um serviço de mês anterior e conta no faturamento daquele mês.";

    /// <summary>
    /// Data da prestação em mês anterior exige confirmação do titular. Ano com declaração anual registrada como
    /// entregue bloqueia a emissão pela tela (item 1.1 do documento de ajustes).
    /// </summary>
    public async Task<string?> ConferirDataPrestacaoAsync(Guid empresaId, DateOnly dataPrestacao, DateOnly hoje,
        bool confirmaMesAnterior, CancellationToken cancelamento)
    {
        var declarada = await declaracoes.BuscarPrimeiroAsync(empresaId,
            item => item.AnoReferencia == dataPrestacao.Year && item.TransmitidaEm != null, cancelamento);
        if (declarada is not null)
        {
            return $"A declaração anual de {dataPrestacao.Year} já foi entregue. Para emitir nota de serviço "
                + "desse ano, abra um chamado para a equipe do Meio.";
        }

        var mesAnterior = dataPrestacao.Year < hoje.Year
            || dataPrestacao.Year == hoje.Year && dataPrestacao.Month < hoje.Month;
        return mesAnterior && !confirmaMesAnterior
            ? TextoMesAnterior + " Confirme para continuar."
            : null;
    }

    public async Task<ResultadoOperacao<AgendamentoNotaFiscal>> CadastrarAgendamentoAsync(
        Guid empresaId,
        Guid usuarioId,
        Guid tomadorId,
        Guid servicoId,
        decimal valor,
        int? diaDoMes,
        CancellationToken cancelamento,
        Guid? identificadorPedido = null)
    {
        if (!ValidadorNotaMei.DiaAgendamentoValido(diaDoMes) || !ValidadorNotaMei.ValorValido(valor)
            || identificadorPedido == Guid.Empty)
        {
            return ResultadoOperacao<AgendamentoNotaFiscal>.Erro(FalhaOperacao.Invalido, "Confira o valor e o dia mensal.");
        }

        if (identificadorPedido is { } id
            && await agendamentos.BuscarAsync(empresaId, id, cancelamento) is { } anterior)
        {
            return CompararAgendamento(anterior, tomadorId, servicoId, valor, diaDoMes);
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
            Id = identificadorPedido ?? Guid.NewGuid(),
            EmpresaId = empresaId,
            TomadorId = tomadorId,
            ServicoPrestadoId = servicoId,
            Valor = valor,
            DiaDoMes = diaDoMes,
            AutorizadoPorUsuarioId = usuarioId,
            AutorizadoEm = relogio.GetUtcNow()
        };

        var resultado = await IncluirAsync(usuarioId, agendamento, agendamentos, cancelamento);
        if (resultado.Falha == FalhaOperacao.Conflito && identificadorPedido.HasValue
            && await agendamentos.BuscarAsync(empresaId, agendamento.Id, cancelamento) is { } registrado)
        {
            return CompararAgendamento(registrado, tomadorId, servicoId, valor, diaDoMes);
        }

        return resultado;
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

    private Task<ResultadoOperacao<TEntidade>> IncluirAsync<TEntidade>(
        Guid usuarioId,
        TEntidade entidade,
        IRepositorioDaEmpresa<TEntidade> repositorio,
        CancellationToken cancelamento)
        where TEntidade : class, IEntidadeDaEmpresa
    {
        repositorio.Adicionar(entidade);
        return SalvarCadastroAsync(usuarioId, entidade, "cadastrar", cancelamento);
    }

    private async Task<ResultadoOperacao<TEntidade>> SalvarCadastroAsync<TEntidade>(
        Guid usuarioId, TEntidade entidade, string acao, CancellationToken cancelamento)
        where TEntidade : class, IEntidadeDaEmpresa
    {
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = entidade.EmpresaId,
            RegistroId = entidade.Id,
            Acao = acao,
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

    private static ResultadoOperacao<AgendamentoNotaFiscal> CompararAgendamento(
        AgendamentoNotaFiscal existente, Guid tomadorId, Guid servicoId, decimal valor, int? diaDoMes)
    {
        return existente.TomadorId == tomadorId && existente.ServicoPrestadoId == servicoId
            && existente.Valor == valor && existente.DiaDoMes == diaDoMes
            ? ResultadoOperacao<AgendamentoNotaFiscal>.Sucesso(existente)
            : ResultadoOperacao<AgendamentoNotaFiscal>.Erro(
                FalhaOperacao.Conflito,
                "O identificador pertence a outro agendamento.");
    }
}

public sealed record DadosPedidoNota(
    Guid TomadorId,
    Guid ServicoId,
    string Descricao,
    decimal Valor,
    DateOnly DataPrestacao,
    string ChaveIdempotencia,
    bool ConfirmaMesAnterior = false);
