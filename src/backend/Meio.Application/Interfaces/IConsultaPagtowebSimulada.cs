using Meio.Domain.Entidade;

namespace Meio.Application.Interfaces;

/// <summary>Consulta evidências fictícias de pagamento para uma guia do simulador.</summary>
public interface IConsultaPagtowebSimulada
{
    /// <summary>Retorna a data de arrecadação quando o exemplo contém um pagamento compatível.</summary>
    /// <param name="guia">Guia de teste usada para correlacionar o retorno.</param>
    /// <param name="emissao">Data de emissão da versão selecionada em Brasília.</param>
    /// <param name="hoje">Data de referência da consulta em Brasília.</param>
    DateOnly? LocalizarPagamento(EventoDasSimulado guia, DateOnly emissao, DateOnly hoje);
}
