using AphEscoteiro.Domain.Entities.Abstractions;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Domain.Entities;

/// <summary>Atendimento prestado a um jovem. É um registro clínico: depois de criado, não muda.</summary>
public class Occurrence : BaseEntity
{
    public required Guid ParticipantId { get; init; }
    public Participant Participant { get; private set; } = null!;
    public required Guid ActivityId { get; init; }
    public Activity Activity { get; private set; } = null!;
    public required Guid RegisteredById { get; init; }
    public User RegisteredBy { get; private set; } = null!;

    /// <summary>Gerada pelo app e repetida em cada tentativa de envio do mesmo atendimento.</summary>
    public required Guid IdempotencyKey { get; init; }

    /// <summary>Hash do que foi enviado, para distinguir um reenvio de um conteúdo alterado.</summary>
    public required string RequestHash { get; init; }

    public required DateTime OccurredAt { get; init; }
    public required OccurrenceType Type { get; init; }
    public required string ChiefComplaint { get; init; }
    public required string InitialDescription { get; init; }
    public required List<string> Procedures { get; init; }
    public string? Interventions { get; init; }
    public required ReferralType ReferralType { get; init; }
    public string? ReferralDestination { get; init; }
    public string? ReferralNotes { get; init; }
    public string? FinalNotes { get; init; }
    public List<VitalSigns> VitalSigns { get; init; } = [];

    public static bool RequiresDestination(ReferralType type) => type is ReferralType.HealthUnit or ReferralType.EmergencyService;
}

/// <summary>Uma aferição de sinais vitais.</summary>
public class VitalSigns
{
    public required DateTime MeasuredAt { get; init; }
    public int? HeartRate { get; init; }
    public int? RespiratoryRate { get; init; }
    public int? SystolicPressure { get; init; }
    public int? DiastolicPressure { get; init; }
    public double? Temperature { get; init; }
    public int? OxygenSaturation { get; init; }
    public int? BloodGlucose { get; init; }
}
