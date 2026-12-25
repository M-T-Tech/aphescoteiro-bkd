using AphEscoteiro.Application.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AphEscoteiro.Infrastructure.Email;

/// <summary>
/// Provisório: ainda não há provedor de e-mail. Em desenvolvimento escreve o token no log;
/// nos demais ambientes nada é enviado e um erro é registrado (sem expor o token).
/// </summary>
public class LogEmailSender(IHostEnvironment environment, ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendPasswordResetAsync(string email, string token, CancellationToken ct)
    {
        if (environment.IsDevelopment())
            logger.LogInformation("Token de redefinição de senha para {Email}: {Token}", email, token);
        else
            logger.LogError("Redefinição de senha solicitada, mas nenhum provedor de e-mail está configurado.");
        return Task.CompletedTask;
    }
}
