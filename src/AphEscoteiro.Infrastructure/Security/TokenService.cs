using System.Security.Cryptography;
using System.Text;
using AphEscoteiro.Application.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AphEscoteiro.Infrastructure.Security;

public class TokenService(JwtOptions options, TimeProvider clock) : ITokenService
{
    public TimeSpan RefreshTokenLifetime => options.RefreshTokenLifetime;

    public AccessToken CreateAccessToken(Guid userId, Guid sessionId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expiresAt = now + options.AccessTokenLifetime;
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = userId.ToString(),
                [JwtOptions.SessionClaim] = sessionId.ToString()
            },
            SigningCredentials = new SigningCredentials(options.SigningKey, SecurityAlgorithms.HmacSha256)
        });
        return new AccessToken(token, expiresAt);
    }

    public string CreateOpaqueToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
