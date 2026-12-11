using System.Globalization;
using System.Text;
using Meio.Domain.Entidade;

namespace Meio.Api.Servicos.Fiscal;

internal static class PdfGuiaDasSimulada
{
    private static readonly CultureInfo CulturaBrasil = CultureInfo.GetCultureInfo("pt-BR");

    public static byte[] Gerar(EventoDasSimulado guia)
    {
        var valor = guia.Valor!.Value.ToString("F2", CulturaBrasil);
        var conteudo = string.Create(CultureInfo.InvariantCulture, $"""
            BT
            /F1 20 Tf
            48 780 Td (Meio - DAS simulado) Tj
            /F1 12 Tf
            0 -30 Td (Documento de teste. Sem validade fiscal. Nao pagar.) Tj
            0 -28 Td (Competencia: {guia.MesReferencia:MM/yyyy}) Tj
            0 -22 Td (Valor de teste: R$ {valor}) Tj
            0 -22 Td (Vencimento simulado: {guia.Vencimento:dd/MM/yyyy}) Tj
            0 -22 Td (Limite simulado: {guia.LimiteAcolhimento:dd/MM/yyyy}) Tj
            0 -22 Td (Identificador: SIM-{guia.Id:N}) Tj
            ET
            """) + "\n";
        string[] objetos =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {conteudo.Length} >>\nstream\n{conteudo}endstream"
        ];
        var pdf = new StringBuilder("%PDF-1.4\n");
        var posicoes = new List<int>(objetos.Length);
        for (var indice = 0; indice < objetos.Length; indice++)
        {
            posicoes.Add(pdf.Length);
            pdf.Append(CultureInfo.InvariantCulture, $"{indice + 1} 0 obj\n{objetos[indice]}\nendobj\n");
        }

        var inicioIndice = pdf.Length;
        pdf.Append(CultureInfo.InvariantCulture, $"xref\n0 {objetos.Length + 1}\n0000000000 65535 f \n");
        foreach (var posicao in posicoes)
        {
            pdf.Append(CultureInfo.InvariantCulture, $"{posicao:D10} 00000 n \n");
        }

        pdf.Append(CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {objetos.Length + 1} /Root 1 0 R >>\nstartxref\n{inicioIndice}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
