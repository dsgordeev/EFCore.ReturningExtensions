using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace EFCore.ReturningExtensions.ConHost.Tests.Data.DesignTime
{
    public class QueueTasksDbContextFactory : IDesignTimeDbContextFactory<QueueTasksDbContext>
    {
        public QueueTasksDbContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .AddUserSecrets(typeof(QueueTasksDbContextFactory).Assembly, optional: true, reloadOnChange: false)
                .Build();

            var connectionStringName = configuration.GetValue<string>("Name")!;
            var connectionString = configuration.GetConnectionString(connectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("connection string is empty");
            }

            var optionsBuilder = new DbContextOptionsBuilder<QueueTasksDbContext>();

            switch (connectionStringName)
            {
                case "Sql":
                    optionsBuilder.UseSqlServer(connectionString);
                    break;
                case "Pg":
                    optionsBuilder.UseNpgsql(connectionString);
                    break;
                case "Pg18":
                    optionsBuilder.UseNpgsql(connectionString, o => o.SetPostgresVersion(18, 0));
                    break;
                case "Sqlite":
                    optionsBuilder.UseSqlite(connectionString);
                    break;
                case "MariaDb":
                    optionsBuilder.UseMySql(connectionString, MariaDbServerVersion.LatestSupportedServerVersion);
                    break;
            }

            return new QueueTasksDbContext(optionsBuilder.Options);
        }
    }
}