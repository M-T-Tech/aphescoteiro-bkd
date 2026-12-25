using AphEscoteiro.Domain.Entities.Abstractions;

namespace AphEscoteiro.Domain.Entities;

/// <summary>Inscrição de um jovem em uma atividade. É ela que dá à equipe de APH acesso aos dados dele.</summary>
public class ActivityEnrollment : BaseEntity
{
    public Guid ActivityId { get; private set; }
    public Guid ParticipantId { get; private set; }

    private ActivityEnrollment() { }

    public ActivityEnrollment(Guid activityId, Guid participantId)
    {
        ActivityId = activityId;
        ParticipantId = participantId;
    }
}
