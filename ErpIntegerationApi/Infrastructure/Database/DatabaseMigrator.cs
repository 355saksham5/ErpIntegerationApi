using DbUp;
using System.Reflection;

namespace ErpIntegerationApi.Infrastructure.Database
{
    public static class DatabaseMigrator
    {
        public static void Migrate(string connectionString)
        {
            var upgrader = DeployChanges.To
                .SqlDatabase(connectionString)
                .WithScriptsEmbeddedInAssembly(
                    Assembly.GetExecutingAssembly(),
                    script => script.Contains(".Database.Scripts."))
                .LogToConsole()
                .Build();

            var result = upgrader.PerformUpgrade();

            if (!result.Successful)
            {
                throw new InvalidOperationException(
                    "Database migration failed.",
                    result.Error);
            }
        }
    }
}
