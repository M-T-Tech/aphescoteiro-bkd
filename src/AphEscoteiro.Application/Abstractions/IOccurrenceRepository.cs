using AphEscoteiro.Domain.Entities;

namespace AphEscoteiro.Application.Abstractions;

/// <summary>
/// Um profissional pode ver: o que ele registrou; o que foi registrado nas atividades em que está aprovado;
/// e todo o histórico de um jovem enquanto os dois estiverem em uma atividade não concluída.
/// </summary>
public interface IOccurrenceRepository
{
    void Add(Occurrence occurrence);
    Task<Occurrence?> GetByKeyAsync(Guid userId, Guid idempotencyKey, CancellationToken ct);
    Task<Occurrence?> GetVisibleAsync(Guid userId, Guid occurrenceId, DateTime now, CancellationToken ct);
    Task<List<Occurrence>> ListVisibleByParticipantAsync(Guid userId, string registrationNumber, DateTime now, CancellationToken ct);

    /// <summary>Registradas pelo próprio profissional, da mais recente para a mais antiga.</summary>
    Task<List<Occurrence>> ListRegisteredByAsync(Guid userId, int? limit, CancellationToken ct);
    Task<int> CountRegisteredByAsync(Guid userId, CancellationToken ct);
}
