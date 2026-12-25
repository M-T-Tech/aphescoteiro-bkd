using System.Globalization;
using System.Text;
using AphEscoteiro.Domain.Entities.Abstractions;

namespace AphEscoteiro.Domain.Entities;

/// <summary>Jovem inscrito em atividades. A ficha médica não é guardada aqui: vem do PAXTU a cada consulta.</summary>
public class Participant : BaseEntity
{
    public string RegistrationNumber { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    /// <summary>Nome sem acentos e em minúsculas, para a busca.</summary>
    public string SearchName { get; private set; } = null!;
    public DateOnly BirthDate { get; private set; }
    public string ScoutGroup { get; private set; } = null!;

    /// <summary>Ramo: Lobinho, Escoteiro, Sênior ou Pioneiro.</summary>
    public string Branch { get; private set; } = null!;

    /// <summary>
    /// Resumo do alerta médico, copiado na inscrição. Fica guardado para as listas continuarem
    /// avisando mesmo com o PAXTU fora do ar.
    /// </summary>
    public string? AlertsSummary { get; private set; }

    private Participant() { }

    public Participant(string registrationNumber, string name, DateOnly birthDate, string scoutGroup, string branch,
        string? alertsSummary = null)
    {
        RegistrationNumber = registrationNumber;
        Name = name.Trim();
        SearchName = Normalize(name);
        BirthDate = birthDate;
        ScoutGroup = scoutGroup;
        Branch = branch;
        AlertsSummary = alertsSummary;
    }

    public static string Normalize(string text)
    {
        var letters = text.Trim().Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Concat(letters).Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
