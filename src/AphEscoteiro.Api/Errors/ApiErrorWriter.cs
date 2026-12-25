using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Errors;

/// <summary>Único ponto que monta respostas de erro.</summary>
public static class ApiErrorWriter
{
    public const string ContentType = "application/problem+json";

    public static Task WriteAsync(HttpContext context, int status, string? code = null, string? detail = null)
    {
        context.Response.StatusCode = status;
        // Sem negociar o formato: o app sempre recebe JSON, qualquer que seja o Accept.
        return context.Response.WriteAsJsonAsync(Create(context, status, code, detail), options: null, ContentType);
    }

    /// <summary>Corpo ilegível ou parâmetro com valor inválido. Não expõe as mensagens internas do .NET.</summary>
    public static IActionResult FromModelState(ActionContext context)
    {
        var fields = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0 && context.ActionDescriptor.Parameters.All(p =>
                p.Name != entry.Key || p.BindingInfo?.BindingSource?.Id != "Body"))
            .Select(entry => entry.Key.StartsWith("$.") ? entry.Key[2..] : entry.Key)
            .Where(field => field is not ("" or "$"))
            .Distinct().ToList();

        var error = fields.Count == 0
            ? Create(context.HttpContext, StatusCodes.Status400BadRequest, null, "O corpo da requisição está ausente ou não é um JSON válido.")
            : Create(context.HttpContext, StatusCodes.Status400BadRequest, null, $"Valor inválido em: {string.Join(", ", fields)}.")
                with { Errors = fields.ToDictionary(field => field, _ => new[] { "Valor inválido." }) };
        return new ObjectResult(error) { StatusCode = error.Status, ContentTypes = { ContentType } };
    }

    private static ApiError Create(HttpContext context, int status, string? code, string? detail)
    {
        var (title, defaultCode, defaultDetail) = Describe(status);
        return new ApiError($"https://httpstatuses.io/{status}", title, status, detail ?? defaultDetail, code ?? defaultCode,
            Activity.Current?.Id ?? context.TraceIdentifier);
    }

    private static (string Title, string Code, string Detail) Describe(int status) => status switch
    {
        400 => ("Requisição inválida", "invalid_request", "A requisição é inválida."),
        401 => ("Não autenticado", "unauthorized", "Sessão inválida ou expirada. Entre novamente."),
        403 => ("Acesso negado", "forbidden", "Você não tem permissão para acessar este recurso."),
        404 => ("Não encontrado", "not_found", "O recurso solicitado não foi encontrado."),
        405 => ("Método não permitido", "method_not_allowed", "Este endereço não aceita esse tipo de operação."),
        409 => ("Conflito", "conflict", "A situação atual do registro não permite esta ação."),
        413 => ("Conteúdo muito grande", "payload_too_large", "Os dados enviados excedem o tamanho permitido."),
        415 => ("Formato não suportado", "unsupported_media_type", "Envie os dados em JSON (Content-Type: application/json)."),
        422 => ("Dados inválidos", "validation_error", "Verifique os dados informados."),
        429 => ("Muitas tentativas", "too_many_requests", "Muitas tentativas em pouco tempo. Aguarde um minuto e tente novamente."),
        503 => ("Serviço indisponível", "service_unavailable", "O serviço está temporariamente indisponível. Tente novamente em instantes."),
        >= 500 => ("Erro interno", "server_error", "Erro interno. Tente novamente em instantes."),
        _ => ("Requisição não atendida", "invalid_request", "Não foi possível atender à requisição.")
    };
}
