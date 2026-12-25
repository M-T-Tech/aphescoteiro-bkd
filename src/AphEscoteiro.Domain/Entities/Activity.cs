using AphEscoteiro.Domain.Entities.Abstractions;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Domain.Entities;

public class Activity : BaseEntity
{
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string Location { get; private set; } = null!;
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public List<string> Coordinators { get; private set; } = [];

    /// <summary>Informado no cadastro, enquanto não existe a inscrição de cada jovem no sistema.</summary>
    public int ParticipantsCount { get; private set; }

    private Activity() { }

    public Activity(Guid id, string name, string description, string location, DateTime startsAt, DateTime endsAt,
        IEnumerable<string> coordinators, int participantsCount)
    {
        if (endsAt <= startsAt) throw new ArgumentException("O término deve ser depois do início.", nameof(endsAt));
        Id = id;
        Name = name;
        Description = description;
        Location = location;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Coordinators = [.. coordinators];
        ParticipantsCount = participantsCount;
    }

    /// <summary>A situação decorre das datas; não é guardada, para nunca ficar desatualizada.</summary>
    public static ActivityStatus StatusAt(DateTime startsAt, DateTime endsAt, DateTime now) =>
        now < startsAt ? ActivityStatus.Upcoming
        : now < endsAt ? ActivityStatus.InProgress
        : ActivityStatus.Finished;

    public bool IsFinished(DateTime now) => StatusAt(StartsAt, EndsAt, now) == ActivityStatus.Finished;
}
