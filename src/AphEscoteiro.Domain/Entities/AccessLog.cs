using AphEscoteiro.Domain.Entities.Abstractions;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Domain.Entities;

/// <summary>
/// Auditoria: quem consultou (ou tentou consultar) dados de um jovem. O momento é o <c>CreatedAt</c>.
/// Não tem chave estrangeira, para o histórico sobreviver à exclusão dos registros.
/// </summary>
public class AccessLog : BaseEntity
{
    public Guid UserId { get; private set; }
    public AccessAction Action { get; private set; }
    public bool Granted { get; private set; }
    public string? RegistrationNumber { get; private set; }
    public Guid? ActivityId { get; private set; }
    public Guid? OccurrenceId { get; private set; }

    private AccessLog() { }

    public AccessLog(Guid userId, AccessAction action, bool granted, string? registrationNumber = null,
        Guid? activityId = null, Guid? occurrenceId = null)
    {
        UserId = userId;
        Action = action;
        Granted = granted;
        RegistrationNumber = registrationNumber;
        ActivityId = activityId;
        OccurrenceId = occurrenceId;
    }
}
