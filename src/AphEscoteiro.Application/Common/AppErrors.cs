namespace AphEscoteiro.Application.Common;

/// <summary>Catálogo de erros da aplicação. Os códigos fazem parte do contrato com o app: não renomear.</summary>
public static class AppErrors
{
    // Gerais
    public static AppException Validation(string message) => new(ErrorKind.Validation, "validation_error", message);
    public static AppException Unauthorized() => new(ErrorKind.Unauthorized, "unauthorized", "Sessão inválida ou expirada. Entre novamente.");
    public const string ConcurrentChangeCode = "conflict";
    public static AppException ConcurrentChange() => Conflict(ConcurrentChangeCode, "Este registro acabou de ser alterado. Atualize a tela e tente novamente.");

    // Autenticação. A senha atual errada é 422, e não 401: o app trata 401 como sessão expirada e sairia da conta.
    public static AppException InvalidCredentials() => new(ErrorKind.Unauthorized, "invalid_credentials", "E-mail ou senha incorretos.");
    public static AppException WrongCurrentPassword() => new(ErrorKind.Validation, "wrong_current_password", "A senha atual não confere.");
    public static AppException InvalidResetToken() => new(ErrorKind.Validation, "invalid_reset_token", "O link de redefinição é inválido ou expirou.");

    // Atividades e convites
    public static AppException ActivityNotFound() => new(ErrorKind.NotFound, "activity_not_found", "Atividade não encontrada.");
    public static AppException InvitationNotFound() => new(ErrorKind.NotFound, "invitation_not_found", "Convite não encontrado.");
    public static AppException ActivityFinished() => Conflict("activity_finished", "Esta atividade já foi concluída.");
    public static AppException AlreadyMember() => Conflict("already_member", "Você já faz parte da equipe desta atividade.");
    public static AppException InvitationPending() => Conflict("invitation_pending", "Você já tem um convite para esta atividade. Responda ao convite.");
    public static AppException RequestRejected() => Conflict("request_rejected", "Sua solicitação não foi aprovada pela coordenação.");
    public static AppException InvitationDeclined() => Conflict("invitation_declined", "Você já recusou o convite para esta atividade.");
    public static AppException InvitationAccepted() => Conflict("invitation_accepted", "Você já aceitou este convite.");

    // Jovens e ficha médica. A resposta é a mesma para jovem inexistente e jovem de outra atividade,
    // para não revelar quem está cadastrado.
    public static AppException NotInTeam() => Forbidden("not_in_team", "Você só pode ver os participantes das atividades em que está aprovado na equipe de APH.");
    public static AppException ParticipantNotAllowed() => Forbidden("participant_not_allowed", "Você só pode consultar jovens das atividades em que está aprovado na equipe de APH.");
    public static AppException MedicalRecordClosed() => Forbidden("medical_record_closed", "A ficha médica só pode ser consultada até o fim da atividade.");
    public static AppException MedicalRecordUnavailable() => new(ErrorKind.NotFound, "medical_record_unavailable", "Este jovem não tem ficha médica disponível no PAXTU.");
    public static AppException PaxtuUnavailable() => new(ErrorKind.Unavailable, "paxtu_unavailable", "Não foi possível consultar o PAXTU agora. Tente novamente em alguns minutos.");

    // Ocorrências
    public static AppException OccurrenceNotFound() => new(ErrorKind.NotFound, "occurrence_not_found", "Ocorrência não encontrada.");
    public static AppException CannotRegisterOccurrence() => Forbidden("not_in_team", "Você só pode registrar atendimentos nas atividades em que está aprovado na equipe de APH.");
    public static AppException ParticipantNotEnrolled() => new(ErrorKind.Validation, "participant_not_enrolled", "Este jovem não está inscrito na atividade selecionada.");
    public static AppException OutsideActivityPeriod() => new(ErrorKind.Validation, "outside_activity_period", "O horário do atendimento está fora do período da atividade.");
    public static AppException OccurrenceAlreadyRegistered() => Conflict("occurrence_already_registered", "Este atendimento já foi registrado em uma tentativa anterior, com dados diferentes. Confira na lista de ocorrências.");

    private static AppException Forbidden(string code, string message) => new(ErrorKind.Forbidden, code, message);
    private static AppException Conflict(string code, string message) => new(ErrorKind.Conflict, code, message);
}
