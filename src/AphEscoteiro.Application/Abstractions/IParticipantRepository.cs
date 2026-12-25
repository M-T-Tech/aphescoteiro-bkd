using AphEscoteiro.Domain.Entities;

namespace AphEscoteiro.Application.Abstractions;

/// <summary>Todas as consultas se limitam aos jovens das atividades em que o profissional está aprovado.</summary>
public interface IParticipantRepository
{
    /// <summary>Cada termo deve aparecer no nome; ou o número deve aparecer no registro.</summary>
    Task<List<Participant>> SearchAsync(Guid userId, string[] nameTerms, string? registrationNumber, int limit, CancellationToken ct);
    Task<Participant?> GetAsync(Guid userId, string registrationNumber, CancellationToken ct);

    /// <summary>O jovem está em alguma atividade não concluída em que o profissional está aprovado?</summary>
    Task<bool> IsInOpenActivityAsync(Guid userId, string registrationNumber, DateTime now, CancellationToken ct);
    /// <summary>O jovem, se estiver inscrito na atividade. Quem chama já conferiu o acesso à atividade.</summary>
    Task<Participant?> GetEnrolledAsync(Guid activityId, string registrationNumber, CancellationToken ct);
    Task<List<Participant>> ListByActivityAsync(Guid activityId, CancellationToken ct);
}

public interface IAccessLogRepository
{
    void Add(AccessLog log);
}
