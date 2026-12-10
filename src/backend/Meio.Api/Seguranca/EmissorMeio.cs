using System.Security.Claims;
using System.Security.Cryptography;
using Meio.Api.Configuracoes;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Meio.Api.Seguranca;

internal sealed class EmissorMeio(ConfiguracaoIdentidade configuracao)
{
    private readonly JsonWebTokenHandler emissor = new();

    public SymmetricSecurityKey Chave
    {
        get;
    } = new(configuracao.ChaveAssinatura.Length == 0
        ? RandomNumberGenerator.GetBytes(32)
        : Convert.FromBase64String(configuracao.ChaveAssinatura));

    public string Emitir(Guid usuario, Guid sessao, DateTimeOffset agora, DateTimeOffset expiraEm)
    {
        return emissor.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = configuracao.Emissor,
            Audience = configuracao.Audiencia,
            TokenType = "at+jwt",
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", usuario.ToString()),
                new Claim("sid", sessao.ToString()),
                new Claim("jti", Guid.NewGuid().ToString("N"))
            ]),
            IssuedAt = agora.UtcDateTime,
            NotBefore = agora.UtcDateTime,
            Expires = expiraEm.UtcDateTime,
            SigningCredentials = new SigningCredentials(Chave, SecurityAlgorithms.HmacSha256)
        });
    }
}
