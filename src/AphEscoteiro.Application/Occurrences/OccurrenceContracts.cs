using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Application.Occurrences;

// Espelham os modelos do app iOS (Core/Models/Domain.swift).

public record VitalSignsDto(
    DateTime? MeasuredAt, int? HeartRate, int? RespiratoryRate, int? SystolicPressure, int? DiastolicPressure,
    double? Temperature, int? OxygenSaturation, int? BloodGlucose);

public record ReferralRequest(ReferralType? Type, string? Destination, string? Notes);

public record CreateOccurrenceRequest(
    string? ParticipantRegistrationNumber, Guid? ActivityId, DateTime? OccurredAt, OccurrenceType? Type,
    string? ChiefComplaint, string? InitialDescription, List<string?>? Procedures, string? Interventions,
    List<VitalSignsDto?>? VitalSigns, ReferralRequest? Referral, string? FinalNotes);

public record ParticipantSummary(string RegistrationNumber, string Name);
public record ActivitySummary(Guid Id, string Name);
public record ReferralResponse(ReferralType Type, string? Destination, string? Notes);

public record OccurrenceResponse(
    Guid Id, ParticipantSummary Participant, ActivitySummary Activity, DateTime OccurredAt, OccurrenceType Type,
    string ChiefComplaint, string InitialDescription, IReadOnlyList<string> Procedures, string? Interventions,
    IReadOnlyList<VitalSignsDto> VitalSigns, ReferralResponse Referral, string? FinalNotes, string RegisteredBy, DateTime CreatedAt)
{
    public static OccurrenceResponse From(Occurrence o) => new(
        o.Id, new(o.Participant.RegistrationNumber, o.Participant.Name), new(o.ActivityId, o.Activity.Name),
        o.OccurredAt, o.Type, o.ChiefComplaint, o.InitialDescription, o.Procedures, o.Interventions,
        [.. o.VitalSigns.OrderBy(v => v.MeasuredAt).Select(v => new VitalSignsDto(v.MeasuredAt, v.HeartRate, v.RespiratoryRate,
            v.SystolicPressure, v.DiastolicPressure, v.Temperature, v.OxygenSaturation, v.BloodGlucose))],
        new(o.ReferralType, o.ReferralDestination, o.ReferralNotes), o.FinalNotes, o.RegisteredBy.Name, o.CreatedAt);
}
