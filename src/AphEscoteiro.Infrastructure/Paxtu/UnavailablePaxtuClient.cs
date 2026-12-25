using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Participants;

namespace AphEscoteiro.Infrastructure.Paxtu;

/// <summary>Usado enquanto não existe a integração oficial: nunca devolve dados inventados.</summary>
public class UnavailablePaxtuClient : IPaxtuClient
{
    public Task<MedicalRecordResponse?> GetMedicalRecordAsync(string registrationNumber, CancellationToken ct) =>
        throw new PaxtuUnavailableException("A integração com o PAXTU ainda não foi configurada.");
}
