using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.ConHost.Tests.Interceptors;
using EFCore.ReturningExtensions.MySql.Extensions;
using EFCore.ReturningExtensions.NonQueryPatch.MySql.Extensions;
using EFCore.ReturningExtensions.NonQueryPatch.Npgsql.Extensions;
using EFCore.ReturningExtensions.NonQueryPatch.Sqlite.Extensions;
using EFCore.ReturningExtensions.NonQueryPatch.SqlServer.Extensions;
using EFCore.ReturningExtensions.Npgsql.Extensions;
using EFCore.ReturningExtensions.Sqlite.Extensions;
using EFCore.ReturningExtensions.SqlServer.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EFCore.ReturningExtensions.ConHost.Tests
{
    internal static class DependencyInjectionExtensions
    {
        public static IServiceCollection AddDbContexts(this IServiceCollection s, IConfiguration c, bool useInject)
        {
            s.AddDbContext<MergeQueueTasksDbContext.Sql>(o =>
                o.UseSqlServer(c.GetConnectionString("Sql"), oo => oo.UseReturningExtensions()));
            s.AddDbContext<ReadQueueTasksDbContext.Sql>(o =>
                o.UseSqlServer(c.GetConnectionString("Sql"), oo => oo.UseReturningExtensions()));
            s.AddDbContext<QueueTasksDbContext.Sql>(o =>
                o.UseSqlServer(c.GetConnectionString("Sql"), oo => oo.UseNonQueryPatchExtensions()));

            s.AddDbContext<MergeQueueTasksDbContext.Pg>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg"), oo => oo.UseReturningExtensions()));
            s.AddDbContext<ReadQueueTasksDbContext.Pg>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg"), oo => oo.UseReturningExtensions()));
            s.AddDbContext<QueueTasksDbContext.Pg>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg"), oo => oo.UseNonQueryPatchExtensions()));

            s.AddDbContext<MergeQueueTasksDbContext.Pg18>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg18"), oo => oo.UseReturningExtensions().SetPostgresVersion(18, 0)));
            s.AddDbContext<ReadQueueTasksDbContext.Pg18>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg18"), oo => oo.UseReturningExtensions().SetPostgresVersion(18, 0)));
            s.AddDbContext<QueueTasksDbContext.Pg18>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg18"), oo => oo.SetPostgresVersion(18, 0).UseNonQueryPatchExtensions()));

            s.AddDbContext<MergeQueueTasksDbContext.Sqlite>(o =>
                o.UseSqlite(c.GetConnectionString("Sqlite"), oo => oo.UseReturningExtensions()));
            s.AddDbContext<ReadQueueTasksDbContext.Sqlite>(o =>
                o.UseSqlite(c.GetConnectionString("Sqlite"), oo => oo.UseReturningExtensions()));
            s.AddDbContext<QueueTasksDbContext.Sqlite>(o =>
                o.UseSqlite(c.GetConnectionString("Sqlite"), oo => oo.UseNonQueryPatchExtensions()));

            s.AddDbContext<MergeQueueTasksDbContext.MariaDb>(o =>
                o.UseMySql(c.GetConnectionString("MariaDb"), MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseReturningExtensions()));
            s.AddDbContext<ReadQueueTasksDbContext.MariaDb>(o =>
                o.UseMySql(c.GetConnectionString("MariaDb"), MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseReturningExtensions()));
            s.AddDbContext<QueueTasksDbContext.MariaDb>(o =>
                o.UseMySql(c.GetConnectionString("MariaDb"), MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseNonQueryPatchExtensions()));

            s.AddSingleton<Func<string, MergeQueueTasksDbContext>>(sp => key => key switch
            {
                "Sql" => sp.GetRequiredService<MergeQueueTasksDbContext.Sql>(),
                "Pg" => sp.GetRequiredService<MergeQueueTasksDbContext.Pg>(),
                "Pg18" => sp.GetRequiredService<MergeQueueTasksDbContext.Pg18>(),
                "Sqlite" => sp.GetRequiredService<MergeQueueTasksDbContext.Sqlite>(),
                "MariaDb" => sp.GetRequiredService<MergeQueueTasksDbContext.MariaDb>(),
                _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
            });
            s.AddSingleton<Func<string, ReadQueueTasksDbContext>>(sp => key => key switch
            {
                "Sql" => sp.GetRequiredService<ReadQueueTasksDbContext.Sql>(),
                "Pg" => sp.GetRequiredService<ReadQueueTasksDbContext.Pg>(),
                "Pg18" => sp.GetRequiredService<ReadQueueTasksDbContext.Pg18>(),
                "Sqlite" => sp.GetRequiredService<ReadQueueTasksDbContext.Sqlite>(),
                "MariaDb" => sp.GetRequiredService<ReadQueueTasksDbContext.MariaDb>(),
                _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
            });
            s.AddSingleton<Func<string, QueueTasksDbContext>>(sp => key => key switch
            {
                "Sql" => sp.GetRequiredService<QueueTasksDbContext.Sql>(),
                "Pg" => sp.GetRequiredService<QueueTasksDbContext.Pg>(),
                "Pg18" => sp.GetRequiredService<QueueTasksDbContext.Pg18>(),
                "Sqlite" => sp.GetRequiredService<QueueTasksDbContext.Sqlite>(),
                "MariaDb" => sp.GetRequiredService<QueueTasksDbContext.MariaDb>(),
                _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
            });

            var useQueue = c.GetValue<bool>("UseQueue")!;
            if (useQueue)
            {
                var n = c.GetValue<string>("Name")!;
                var batchSize = c.GetValue<int>("BatchSize")!;
                var connectionString = c.GetConnectionString(n);
                var lockHints = new LockHintsCommandInterceptor();

                switch (n)
                {
                    case "Sql":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseSqlServer(connectionString, oo => oo.UseReturningExtensions())
                                .AddInterceptors(lockHints));
                        s.AddDbContextFactory<QueueTasksDbContext>(o => 
                            o.UseSqlServer(connectionString, oo => oo.UseNonQueryPatchExtensions()));
                        break;
                    case "Pg":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseNpgsql(connectionString, oo => oo.UseReturningExtensions())
                                .AddInterceptors());
                        s.AddDbContextFactory<QueueTasksDbContext>(o => 
                            o.UseNpgsql(connectionString, oo => oo.UseNonQueryPatchExtensions()));
                        break;
                    case "Pg18":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseNpgsql(connectionString, oo => oo.UseReturningExtensions().SetPostgresVersion(18, 0))
                                .AddInterceptors());
                        s.AddDbContextFactory<QueueTasksDbContext>(o => 
                            o.UseNpgsql(connectionString, oo => oo.SetPostgresVersion(18, 0).UseNonQueryPatchExtensions()));
                        break;
                    case "Sqlite":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseSqlite(connectionString, oo => oo.UseReturningExtensions())
                                .AddInterceptors());
                        s.AddDbContextFactory<QueueTasksDbContext>(o => 
                            o.UseSqlite(connectionString, oo => oo.UseNonQueryPatchExtensions()));
                        break;
                    case "MariaDb":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseMySql(connectionString, MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseReturningExtensions())
                                .AddInterceptors());
                        s.AddDbContextFactory<QueueTasksDbContext>(o => 
                            o.UseMySql(connectionString, MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseNonQueryPatchExtensions()));
                        break;
                }
            }

            return s;
        }
    }
}
