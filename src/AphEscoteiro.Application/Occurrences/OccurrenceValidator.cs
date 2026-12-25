using AphEscoteiro.Application.Common;
using AphEscoteiro.Domain.Entities;

namespace AphEscoteiro.Application.Occurrences;

/// <summary>As mesmas regras do formulário do app (NewOccurrenceInteractor), mais limites de tamanho e de datas.</summary>
public static class OccurrenceValidator
{
    /// <summary>Tolerância para relógios de celular adiantados.</summary>
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(10);

    private const int ShortText = 500, LongText = 5000, MaximumProcedures = 50, MaximumReadings = 100;

    public static void Validate(CreateOccurrenceRequest request, DateTime now)
    {
        Require(!string.IsNullOrWhiteSpace(request.ParticipantRegistrationNumber), "Selecione o participante.");
        Require(request.ActivityId is not null, "Selecione a atividade.");
        Require(request.Type is not null, "Escolha o tipo de ocorrência.");
        Require(!string.IsNullOrWhiteSpace(request.ChiefComplaint), "Descreva a queixa principal.");
        Require(request.OccurredAt is not null, "Informe a data e o horário do atendimento.");
        ValidateDate(request.OccurredAt!.Value, now, "do atendimento");

        var procedures = request.Procedures ?? [];
        Require(procedures.Any(p => !string.IsNullOrWhiteSpace(p)) || !string.IsNullOrWhiteSpace(request.Interventions),
            "Registre ao menos um procedimento ou a intervenção realizada.");
        Require(procedures.Count <= MaximumProcedures, $"Informe no máximo {MaximumProcedures} procedimentos.");

        Require(request.Referral?.Type is not null, "Informe o encaminhamento.");
        Require(!Occurrence.RequiresDestination(request.Referral!.Type!.Value) || !string.IsNullOrWhiteSpace(request.Referral.Destination),
            "Informe para onde o jovem foi encaminhado.");

        foreach (var procedure in procedures) RequireLength(procedure, ShortText, "Procedimento");
        RequireLength(request.ChiefComplaint, ShortText, "Queixa principal");
        RequireLength(request.InitialDescription, LongText, "Descrição inicial");
        RequireLength(request.Interventions, LongText, "Intervenções");
        RequireLength(request.Referral.Destination, ShortText, "Destino do encaminhamento");
        RequireLength(request.Referral.Notes, LongText, "Observações do encaminhamento");
        RequireLength(request.FinalNotes, LongText, "Observações finais");

        var readings = request.VitalSigns ?? [];
        Require(readings.Count <= MaximumReadings, $"Informe no máximo {MaximumReadings} aferições de sinais vitais.");
        foreach (var reading in readings) ValidateReading(reading, now);
    }

    private static void ValidateReading(VitalSignsDto? reading, DateTime now)
    {
        Require(reading?.MeasuredAt is not null, "Informe o horário dos sinais vitais.");
        ValidateDate(reading!.MeasuredAt!.Value, now, "dos sinais vitais");
        RequireRange(reading.HeartRate, 20, 250, "FC");
        RequireRange(reading.RespiratoryRate, 4, 60, "FR");
        RequireRange(reading.SystolicPressure, 50, 260, "PA sistólica");
        RequireRange(reading.DiastolicPressure, 30, 160, "PA diastólica");
        RequireRange(reading.Temperature, 30, 43, "Temperatura");
        RequireRange(reading.OxygenSaturation, 50, 100, "SpO₂");
        RequireRange(reading.BloodGlucose, 20, 600, "Glicemia");
    }

    private static void ValidateDate(DateTime value, DateTime now, string what)
    {
        Require(value.Kind != DateTimeKind.Unspecified, $"O horário {what} deve informar o fuso.");
        Require(value.ToUniversalTime() <= now + ClockTolerance, $"O horário {what} está no futuro. Confira a data e a hora.");
    }

    private static void RequireRange(double? value, double minimum, double maximum, string name) =>
        Require(value is null || (value >= minimum && value <= maximum),
            $"{name} fora da faixa esperada ({minimum}–{maximum}). Confira o valor.");

    private static void RequireLength(string? value, int maximum, string name) =>
        Require(value is null || value.Length <= maximum, $"{name}: use no máximo {maximum} caracteres.");

    private static void Require(bool condition, string message)
    {
        if (!condition) throw AppErrors.Validation(message);
    }
}
