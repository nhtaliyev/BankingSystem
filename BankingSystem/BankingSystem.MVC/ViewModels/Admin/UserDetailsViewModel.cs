using BankingSystem.MVC.Constants;
using BankingSystem.MVC.Enums;

namespace BankingSystem.MVC.ViewModels.Admin
{
    public class UserDetailsViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public DateTime Birthday { get; set; }

        public List<string> Roles { get; set; } = [];

        public bool IsDeactivated { get; set; }

        public bool IsSelf { get; set; }
        public bool ViewerIsSuperAdmin { get; set; }

        public bool IsAdmin => Roles.Contains(RoleNames.Admin);
        public bool IsSuperAdmin => Roles.Contains(RoleNames.SuperAdmin);

        public bool CanManage => !IsSelf && !IsSuperAdmin && (!IsAdmin || ViewerIsSuperAdmin);
        public bool CanDeactivate => CanManage && !IsDeactivated;
        public bool CanReactivate => CanManage && IsDeactivated;

        public bool CanGrantAdmin => ViewerIsSuperAdmin && !IsSelf && !IsSuperAdmin && !IsAdmin;
        public bool CanRevokeAdmin => ViewerIsSuperAdmin && !IsSelf && !IsSuperAdmin && IsAdmin;

        public List<AdminAccountViewModel> Accounts { get; set; } = [];

        public string BirthdayDisplay => Birthday.ToString("yyyy-MM-dd");
    }

    public class AdminAccountViewModel
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public Currency Currency { get; set; }
        public AccountStatus Status { get; set; }
        public List<AdminCardViewModel> Cards { get; set; } = [];

        public bool CanBlock => Status is AccountStatus.Active or AccountStatus.Frozen;
        public bool CanUnblock => Status == AccountStatus.Blocked;
        public bool CanDeposit => Status == AccountStatus.Active;
        public bool CanWithdraw => Status == AccountStatus.Active && Balance > 0;
    }

    public class AdminCardViewModel
    {
        public int Id { get; set; }
        public string CardNumberLast4 { get; set; } = string.Empty;
        public DateTime ExpiryDate { get; set; }
        public CardStatus Status { get; set; }
        public decimal Balance { get; set; }
        public decimal DailyLimit { get; set; }
        public uint RowVersion { get; set; }

        public string MaskedNumber => $"•••• •••• •••• {CardNumberLast4}";
        public string ExpiryDisplay => ExpiryDate.ToString("MM/yy");

        public bool CanBlock => Status is CardStatus.Active or CardStatus.Frozen;
        public bool CanUnblock => Status == CardStatus.Blocked;
        public bool CanSetLimit => Status is CardStatus.Active or CardStatus.Frozen;
    }
}
