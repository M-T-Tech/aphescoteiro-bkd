using System.Text.Json.Serialization;

namespace AphEscoteiro.Api.Errors;

/// <summary>Corpo de todo erro da API: ProblemDetails (RFC 9457) com um código estável.</summary>
/// <param name="Title">Resumo do tipo de erro.</param>
/// <param name="Status">Status HTTP.</param>
/// <param name="Detail">Mensagem em português, pronta para exibir ao usuário.</param>
/// <param name="Code">Identificador estável, para o app decidir o que fazer.</param>
/// <param name="TraceId">Identifica a requisição nos logs.</param>
/// <param name="Errors">Problemas por campo, quando houver.</param>
public record ApiError(
    string Type, string Title, int Status, string Detail, string Code, string TraceId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyDictionary<string, string[]>? Errors = null);
