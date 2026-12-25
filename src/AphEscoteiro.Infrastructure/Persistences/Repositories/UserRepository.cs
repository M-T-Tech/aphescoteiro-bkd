using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AphEscoteiro.Infrastructure.Persistences.Repositories;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) => db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct) => db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
    public void Add(User user) => db.Users.Add(user);
}
