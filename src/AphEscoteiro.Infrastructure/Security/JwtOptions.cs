using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AphEscoteiro.Infrastructure.Security;

public class JwtOptions
{
    public const string SessionClaim = "sid";

    public string Issuer { get; }
    public string Audience { get; }
    public SymmetricSecurityKey SigningKey { get; }
    public TimeSpan AccessTokenLifetime { get; }
    public TimeSpan RefreshTokenLifetime { get; }

    public JwtOptions(IConfiguration configuration)
    {
        var section = configuration.GetSection("Jwt");
        var secret = section["Secret"];
        if (secret is null || Encoding.UTF8.GetByteCount(secret) < 32)
            throw new InvalidOperationException(
                "Configure Jwt:Secret com pelo menos 32 bytes (user-secrets em desenvolvimento, variável Jwt__Secret em produção). Veja o README.");

        SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        Issuer = section["Issuer"] ?? "aphescoteiro-api";
        Audience = section["Audience"] ?? "aphescoteiro-app";
        AccessTokenLifetime = TimeSpan.FromMinutes(int.Parse(section["AccessTokenMinutes"] ?? "15"));
        RefreshTokenLifetime = TimeSpan.FromDays(int.Parse(section["RefreshTokenDays"] ?? "30"));
    }
}
