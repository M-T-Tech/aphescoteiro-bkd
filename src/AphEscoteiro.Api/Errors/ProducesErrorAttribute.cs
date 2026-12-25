using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Errors;

/// <summary>Documenta no OpenAPI um erro que o endpoint pode devolver.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class ProducesErrorAttribute(int statusCode)
    : ProducesResponseTypeAttribute(typeof(ApiError), statusCode, ApiErrorWriter.ContentType);
