namespace BankingSystem.Business.DTOs.AuditDTOs
{
    public record AuditEntryDto(
        int Id,
        string Action,
        string ActorUserId,
        string ActorName,
        string TargetUserId,
        string TargetName,
        string Details,
        DateTime CreatedAt);
}
