using AphEscoteiro.Application.Abstractions;
using Microsoft.AspNetCore.Identity;

namespace AphEscoteiro.Infrastructure.Security;

/// <summary>PBKDF2 com salt, na implementação do ASP.NET Core Identity.</summary>
public class PasswordHasher : IPasswordHasher
{
    private static readonly object Owner = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(Owner, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(Owner, hash, password) != PasswordVerificationResult.Failed;
}
