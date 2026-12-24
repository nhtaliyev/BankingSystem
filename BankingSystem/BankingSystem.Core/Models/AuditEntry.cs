using BankingSystem.Core.Enums;

namespace BankingSystem.Core.Models
{
    // One administrator action. Rows are only ever added.
    public class AuditEntry : BaseModel
    {
        public AuditAction Action { get; set; }

        public string ActorUserId { get; set; } = null!;
        public AppUser Actor { get; set; } = null!;

        // The customer whose profile, account or card was affected.
        public string TargetUserId { get; set; } = null!;
        public AppUser Target { get; set; } = null!;

        public string Details { get; set; } = null!;
    }
}
