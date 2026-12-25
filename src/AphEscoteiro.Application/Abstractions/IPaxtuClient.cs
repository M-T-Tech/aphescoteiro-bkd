using AphEscoteiro.Application.Participants;

namespace AphEscoteiro.Application.Abstractions;

/// <summary>Acesso ao PAXTU. A integração oficial entra aqui, sem mudar o restante do sistema.</summary>
public interface IPaxtuClient
{
    /// <summary>Ficha do jovem, ou null se ele não tem ficha.</summary>
    /// <exception cref="PaxtuUnavailableException">O PAXTU não respondeu.</exception>
    Task<MedicalRecordResponse?> GetMedicalRecordAsync(string registrationNumber, CancellationToken ct);
}

public class PaxtuUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
