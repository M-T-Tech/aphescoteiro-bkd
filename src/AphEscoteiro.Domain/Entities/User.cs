using AphEscoteiro.Domain.Entities.Abstractions;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Domain.Entities;

/// <summary>Profissional de APH que acessa o aplicativo.</summary>
public class User : BaseEntity
{
    public string Name { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Phone { get; private set; }
    public string? ScoutGroup { get; private set; }
    public string? Profession { get; private set; }
    public AphStatus AphStatus { get; private set; }
    public string PasswordHash { get; private set; } = null!;

    private User() { }

    public User(string name, string email, string passwordHash, AphStatus aphStatus,
        string? phone = null, string? scoutGroup = null, string? profession = null)
    {
        Name = name.Trim();
        Email = NormalizeEmail(email);
        PasswordHash = passwordHash;
        AphStatus = aphStatus;
        Phone = phone;
        ScoutGroup = scoutGroup;
        Profession = profession;
    }

    public void ChangePasswordHash(string passwordHash) => PasswordHash = passwordHash;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
