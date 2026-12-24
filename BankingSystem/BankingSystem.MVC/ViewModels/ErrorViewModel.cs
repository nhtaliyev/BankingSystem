namespace BankingSystem.MVC.ViewModels
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }

        public string Title { get; set; } = "We couldn't complete that";

        public string? Message { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}