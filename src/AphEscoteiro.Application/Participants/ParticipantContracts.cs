using AphEscoteiro.Domain.Entities;

namespace AphEscoteiro.Application.Participants;

// Espelham os modelos do app iOS (Core/Models/Domain.swift).

public record ParticipantResponse(
    string RegistrationNumber, string Name, DateOnly BirthDate, string ScoutGroup, string Branch,
    bool HasMedicalAlerts, string? AlertsSummary)
{
    public static ParticipantResponse From(Participant p) =>
        new(p.RegistrationNumber, p.Name, p.BirthDate, p.ScoutGroup, p.Branch, p.AlertsSummary is not null, p.AlertsSummary);
}

public record MedicalRecordResponse(
    string RegistrationNumber, string? BloodType, IReadOnlyList<string> Allergies, IReadOnlyList<string> Conditions,
    IReadOnlyList<MedicationResponse> Medications, IReadOnlyList<string> DietaryRestrictions,
    IReadOnlyList<EmergencyContactResponse> EmergencyContacts, string? HealthInsurance, string? Notes,
    DateTime? UpdatedAt, string Source);

public record MedicationResponse(string Name, string? Dosage, string? Schedule);
public record EmergencyContactResponse(string Name, string Relationship, string Phone);
