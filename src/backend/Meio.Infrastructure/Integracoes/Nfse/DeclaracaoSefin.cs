using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Schema;

namespace Meio.Infrastructure.Integracoes.Nfse;

/// <summary>DPS assinada e validada para uso na Produção Restrita.</summary>
public sealed record DeclaracaoSefin(string Identificador, string Xml)
{
    private const string NamespaceFiscal = "http://www.sped.fazenda.gov.br/nfse";
    private const string Versao = "1.02";

    /// <summary>Assina a DPS em nome do emitente indicado e valida o resultado com o XSD oficial.</summary>
    public static DeclaracaoSefin Assinar(
        Stream entrada,
        string pastaEsquemas,
        string cnpjEmitente,
        X509Certificate2 certificado)
    {
        using var leitor = XmlReader.Create(entrada, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 256_000
        });
        var documento = new XmlDocument { PreserveWhitespace = true };
        documento.Load(leitor);

        var raiz = documento.DocumentElement;
        var espacos = new XmlNamespaceManager(documento.NameTable);
        espacos.AddNamespace("n", NamespaceFiscal);
        var informacoes = raiz?.SelectSingleNode("n:infDPS", espacos) as XmlElement;
        var identificador = informacoes?.GetAttribute("Id");
        var cnpj = informacoes?.SelectSingleNode("n:prest/n:CNPJ", espacos)?.InnerText;
        var cnpjTomador = informacoes?.SelectSingleNode("n:toma/n:CNPJ", espacos)?.InnerText;

        if (raiz is null || raiz.LocalName != "DPS" || raiz.NamespaceURI != NamespaceFiscal
            || raiz.GetAttribute("versao") != Versao
            || informacoes?.SelectSingleNode("n:tpAmb", espacos)?.InnerText != "2"
            || identificador is null || !IdentificadorValido(identificador)
            || cnpj is null || !CnpjValido(cnpj) || !CnpjValido(cnpjTomador)
            || !string.Equals(cnpj, cnpjEmitente, StringComparison.Ordinal)
            || !identificador.AsSpan(11, 14).SequenceEqual(cnpj)
            || informacoes.SelectSingleNode("n:tpEmit", espacos)?.InnerText != "1"
            || informacoes.SelectSingleNode("n:prest/n:regTrib/n:opSimpNac", espacos)?.InnerText != "2"
            || informacoes.SelectSingleNode("n:subst", espacos) is not null
            || documento.GetElementsByTagName("Signature", SignedXml.XmlDsigNamespaceUrl).Count != 0)
        {
            throw new InvalidDataException(
                "Use uma DPS 1.02 avulsa de Produção Restrita, sem assinatura, do MEI configurado e com tomador CNPJ.");
        }

        if (documento.FirstChild is XmlDeclaration declaracao)
        {
            documento.RemoveChild(declaracao);
        }

        using var chave = certificado.GetRSAPrivateKey()
            ?? throw new CryptographicException("O e-CNPJ deve conter uma chave privada RSA.");
        var assinatura = new SignedXml(documento) { SigningKey = chave };
        assinatura.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigC14NTransformUrl;
        assinatura.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;

        var referencia = new Reference("#" + identificador) { DigestMethod = SignedXml.XmlDsigSHA256Url };
        referencia.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        referencia.AddTransform(new XmlDsigC14NTransform());
        assinatura.AddReference(referencia);

        var informacoesChave = new KeyInfo();
        informacoesChave.AddClause(new KeyInfoX509Data(certificado));
        assinatura.KeyInfo = informacoesChave;
        assinatura.ComputeSignature();
        var elementoAssinatura = (XmlElement)documento.ImportNode(assinatura.GetXml(), true);
        raiz.AppendChild(elementoAssinatura);

        var esquemas = new XmlSchemaSet { XmlResolver = new ResolvedorEsquemas(pastaEsquemas) };
        using var esquema = File.OpenRead(Path.Combine(pastaEsquemas, "DPS_v1.02.xsd"));
        ValidarEsquema(documento, esquema, pastaEsquemas, esquemas);
        var verificacao = new SignedXml(documento);
        verificacao.LoadXml(elementoAssinatura);
        if (!verificacao.CheckSignature(certificado, verifySignatureOnly: true))
        {
            throw new InvalidDataException("A assinatura da DPS não pôde ser verificada localmente.");
        }

        return new DeclaracaoSefin(identificador, documento.OuterXml);
    }

    internal static bool IdentificadorValido(string identificador) =>
        Regex.IsMatch(identificador, @"\ADPS[0-9]{7}2[A-Z0-9]{12}[0-9]{22}\z");

    private static bool CnpjValido(string? valor) =>
        valor is not null && Regex.IsMatch(valor, @"\A[A-Z0-9]{12}[0-9]{2}\z");

    private static void ValidarEsquema(
        XmlDocument documento, Stream esquema, string pastaEsquemas, XmlSchemaSet esquemas)
    {
        var enderecoEsquema = new Uri(Path.GetFullPath(Path.Combine(pastaEsquemas, "DPS_v1.02.xsd")));
        using var leitor = XmlReader.Create(esquema, new XmlReaderSettings(), enderecoEsquema.AbsoluteUri);
        esquemas.Add(NamespaceFiscal, leitor);
        esquemas.Compile();
        documento.Schemas = esquemas;
        documento.Validate(null);
    }

    private sealed class ResolvedorEsquemas(string pasta) : XmlResolver
    {
        public override ICredentials? Credentials
        {
            set
            {
            }
        }

        public override object GetEntity(Uri absoluteUri, string? role, Type? ofObjectToReturn)
        {
            var nome = absoluteUri.IsFile ? Path.GetFileName(absoluteUri.LocalPath) : string.Empty;
            return nome switch
            {
                "tiposComplexos_v1.02.xsd" or "tiposSimples_v1.02.xsd" or "xmldsig-core-schema.xsd" =>
                    File.OpenRead(Path.Combine(pasta, nome)),
                _ => throw new XmlException("Dependência XSD não reconhecida.")
            };
        }
    }
}
