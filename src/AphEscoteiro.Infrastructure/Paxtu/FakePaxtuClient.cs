using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Participants;

namespace AphEscoteiro.Infrastructure.Paxtu;

/// <summary>
/// PAXTU simulado, com as fichas fictícias do modo demonstração do app. Só desenvolvimento e testes.
/// Registro 7890123 simula o PAXTU fora do ar; quem não está na lista não tem ficha (ex.: 6789012).
/// </summary>
public class FakePaxtuClient : IPaxtuClient
{
    public Task<MedicalRecordResponse?> GetMedicalRecordAsync(string registrationNumber, CancellationToken ct) =>
        registrationNumber == "7890123"
            ? throw new PaxtuUnavailableException("Indisponibilidade simulada.")
            : Task.FromResult(Records.GetValueOrDefault(registrationNumber));

    private static readonly Dictionary<string, MedicalRecordResponse> Records = new[]
    {
        Record("1234567", "O+", 45, allergies: ["Penicilina (anafilaxia)", "Picada de abelha"],
            medications: [new("Loratadina", "10 mg", "Se necessário")],
            contacts: [new("Cláudia Andrade", "Mãe", "(11) 99876-5432"), new("Rogério Silva", "Pai", "(11) 98111-2233")],
            insurance: "Unimed — 0 123 456789 00-1", notes: "Possui caneta de adrenalina na mochila (bolso lateral)."),
        Record("2345678", "A+", 90, allergies: ["Poeira", "Ácaros"], conditions: ["Asma moderada"],
            medications: [new("Salbutamol spray", "2 jatos", "Em crise"), new("Budesonida", "200 mcg", "12/12h")],
            diet: ["Vegetariana"], contacts: [new("Helena Costa", "Mãe", "(11) 97654-3210")]),
        Record("3456789", "B+", 12, diet: ["Intolerância à lactose"],
            contacts: [new("Renata Lima", "Mãe", "(11) 96543-2109")], insurance: "SulAmérica"),
        Record("4567890", "AB−", 200, conditions: ["Enxaqueca"], medications: [new("Dipirona", "500 mg", "Se dor")],
            contacts: [new("Marcelo Souza", "Pai", "(11) 95432-1098")]),
        Record("5678901", "O−", 20, conditions: ["Diabetes mellitus tipo 1"],
            medications: [new("Insulina glargina", "18 UI", "22h"), new("Insulina lispro", "Conforme contagem", "Refeições")],
            diet: ["Controle de carboidratos"], contacts: [new("Sandra Martins", "Mãe", "(11) 94321-0987")],
            insurance: "Bradesco Saúde", notes: "Leva glicosímetro e sachês de glicose. Sinais de hipoglicemia: sudorese e tremor.")
    }.ToDictionary(r => r.RegistrationNumber);

    private static MedicalRecordResponse Record(string registrationNumber, string bloodType, int updatedDaysAgo,
        string[]? allergies = null, string[]? conditions = null, MedicationResponse[]? medications = null, string[]? diet = null,
        EmergencyContactResponse[]? contacts = null, string? insurance = null, string? notes = null) =>
        new(registrationNumber, bloodType, allergies ?? [], conditions ?? [], medications ?? [], diet ?? [], contacts ?? [],
            insurance, notes, DateTime.UtcNow.Date.AddDays(-updatedDaysAgo), "PAXTU (simulado)");
}
