using Microsoft.AspNetCore.Http;

namespace BankingSystem.Business.Exceptions
{
    // the idempotency key already belongs to a completed transaction with different details.
    public class IdempotencyKeyReusedException : AppException
    {
        public IdempotencyKeyReusedException(string message) : base(message, StatusCodes.Status422UnprocessableEntity)
        {
        }

        public override string Code => "idempotency_key_reused";
    }
}
