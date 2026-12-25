namespace AphEscoteiro.Application.Common;

public enum ErrorKind
{
    /// <summary>Dados enviados inválidos.</summary>
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,

    /// <summary>Dados válidos, mas a situação atual do registro não permite a ação.</summary>
    Conflict,

    /// <summary>Um serviço externo não respondeu.</summary>
    Unavailable
}

/// <summary>Erro esperado de negócio. <see cref="Code"/> é estável; a mensagem é exibida ao usuário.</summary>
public class AppException(ErrorKind kind, string code, string message) : Exception(message)
{
    public ErrorKind Kind { get; } = kind;
    public string Code { get; } = code;
}
