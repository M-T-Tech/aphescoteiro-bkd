namespace AphEscoteiro.Domain.Enums;

/// <summary>Situação do profissional na equipe de APH de uma atividade.</summary>
public enum MembershipStatus
{
    /// <summary>Convidado pela organização, sem resposta.</summary>
    Invited,

    /// <summary>Pediu para participar e aguarda aprovação.</summary>
    Requested,

    /// <summary>Faz parte da equipe.</summary>
    Approved,

    /// <summary>A organização recusou a solicitação.</summary>
    Rejected,

    /// <summary>O profissional recusou o convite.</summary>
    Declined
}
