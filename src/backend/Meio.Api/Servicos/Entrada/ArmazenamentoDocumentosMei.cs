using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;

namespace Meio.Api.Servicos.Entrada;

/// <summary>Grava anexos na pasta privada configurada em <c>Documentos:DiretorioPrivado</c>.</summary>
internal sealed class ArmazenamentoDocumentosMei(IConfiguration configuracao, TimeProvider relogio)
{
    public const int TamanhoMaximo = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> Extensoes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["application/pdf"] = ".pdf",
        ["image/png"] = ".png",
        ["image/jpeg"] = ".jpg"
    };

    public bool Configurado => configuracao["Documentos:DiretorioPrivado"] is { } raiz
        && !string.IsNullOrWhiteSpace(raiz) && Path.IsPathFullyQualified(raiz);

    /// <summary>Confere tipo (PDF, PNG ou JPG), nome e tamanho (até 5 MB).</summary>
    public static bool Valido(AnexoMei? anexo, out byte[] conteudo)
    {
        conteudo = [];
        if (anexo is null || string.IsNullOrWhiteSpace(anexo.Nome) || anexo.Nome.Length > 200
            || !Extensoes.ContainsKey(anexo.Tipo ?? ""))
        {
            return false;
        }

        try
        {
            conteudo = Convert.FromBase64String(anexo.ConteudoBase64 ?? "");
        }
        catch (FormatException)
        {
            return false;
        }

        return conteudo.Length is > 0 and <= TamanhoMaximo;
    }

    public async Task<Documento> GuardarAsync(Guid empresaId, AnexoMei anexo, byte[] conteudo,
        CancellationToken cancelamento)
    {
        var raiz = configuracao["Documentos:DiretorioPrivado"]!;
        var chave = Guid.NewGuid().ToString("N") + Extensoes[anexo.Tipo];
        var pasta = Directory.CreateDirectory(Path.Combine(raiz, empresaId.ToString("N")));
        await File.WriteAllBytesAsync(Path.Combine(pasta.FullName, chave), conteudo, cancelamento);
        return new Documento
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            NomeArquivo = Path.GetFileName(anexo.Nome.Trim()),
            TipoConteudo = anexo.Tipo.ToLowerInvariant(),
            ChaveArmazenamento = chave,
            GuardadoEm = relogio.GetUtcNow()
        };
    }
}
