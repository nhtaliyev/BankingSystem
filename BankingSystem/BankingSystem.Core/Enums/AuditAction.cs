namespace BankingSystem.Core.Enums
{
    // Stored by name, so values can be reordered but not renamed.
    public enum AuditAction
    {
        Deposit,
        Withdrawal,
        AccountStatusChanged,
        AccountBlocked,
        AccountUnblocked,
        CardIssued,
        CardStatusChanged,
        CardBlocked,
        CardUnblocked,
        CardLimitChanged,
        ProfileUpdated,
        UserDeactivated,
        UserReactivated,
        RoleAssigned,
        RoleRemoved
    }
}
