using Microsoft.EntityFrameworkCore;

namespace BankingSystem.Tests.Infrastructure
{
    public class MigrationTests(BankDatabase database)
    {
        [Fact]
        public void Every_model_change_has_a_migration()
        {
            using var context = database.CreateContext();
            Assert.False(context.Database.HasPendingModelChanges(), "Run: dotnet ef migrations add <Name>");
        }
    }
}
