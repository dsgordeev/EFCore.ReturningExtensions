using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.ConHost.Tests.Interceptors;
using EFCore.ReturningExtensions.MySql.Extensions;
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
                o.UseSqlServer(c.GetConnectionString("Sql"), oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<ReadQueueTasksDbContext.Sql>(o =>
                o.UseSqlServer(c.GetConnectionString("Sql"), oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<QueueTasksDbContext.Sql>(o =>
                o.UseSqlServer(c.GetConnectionString("Sql")));

            s.AddDbContext<MergeQueueTasksDbContext.Pg>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg"), oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<ReadQueueTasksDbContext.Pg>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg"), oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<QueueTasksDbContext.Pg>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg")));

            s.AddDbContext<MergeQueueTasksDbContext.Pg18>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg18"), oo => oo.UseReturningExtensions(useInject).SetPostgresVersion(18, 0)));
            s.AddDbContext<ReadQueueTasksDbContext.Pg18>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg18"), oo => oo.UseReturningExtensions(useInject).SetPostgresVersion(18, 0)));
            s.AddDbContext<QueueTasksDbContext.Pg18>(o =>
                o.UseNpgsql(c.GetConnectionString("Pg18"), oo => oo.SetPostgresVersion(18, 0)));

            s.AddDbContext<MergeQueueTasksDbContext.Sqlite>(o =>
                o.UseSqlite(c.GetConnectionString("Sqlite"), oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<ReadQueueTasksDbContext.Sqlite>(o =>
                o.UseSqlite(c.GetConnectionString("Sqlite"), oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<QueueTasksDbContext.Sqlite>(o =>
                o.UseSqlite(c.GetConnectionString("Sqlite")));

            s.AddDbContext<MergeQueueTasksDbContext.MariaDb>(o =>
                o.UseMySql(c.GetConnectionString("MariaDb"), MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<ReadQueueTasksDbContext.MariaDb>(o =>
                o.UseMySql(c.GetConnectionString("MariaDb"), MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseReturningExtensions(useInject)));
            s.AddDbContext<QueueTasksDbContext.MariaDb>(o =>
                o.UseMySql(c.GetConnectionString("MariaDb"), MariaDbServerVersion.LatestSupportedServerVersion));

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
                var cachedMaterialization = new CachedMaterializationInterceptor(batchSize);

                switch (n)
                {
                    case "Sql":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseSqlServer(connectionString, oo => oo.UseReturningExtensions(useInject))
                                .AddInterceptors(cachedMaterialization, lockHints));
                        s.AddDbContextFactory<QueueTasksDbContext>(o => o.UseSqlServer(connectionString));
                        break;
                    case "Pg":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseNpgsql(connectionString, oo => oo.UseReturningExtensions(useInject))
                                .AddInterceptors(cachedMaterialization));
                        s.AddDbContextFactory<QueueTasksDbContext>(o => o.UseNpgsql(connectionString));
                        break;
                    case "Pg18":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseNpgsql(connectionString, oo => oo.UseReturningExtensions(useInject).SetPostgresVersion(18, 0))
                                .AddInterceptors(cachedMaterialization));
                        s.AddDbContextFactory<QueueTasksDbContext>(o => o.UseNpgsql(connectionString, oo => oo.SetPostgresVersion(18, 0)));
                        break;
                    case "Sqlite":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseSqlite(connectionString, oo => oo.UseReturningExtensions(useInject))
                                .AddInterceptors(cachedMaterialization));
                        s.AddDbContextFactory<QueueTasksDbContext>(o => o.UseSqlite(connectionString));
                        break;
                    case "MariaDb":
                        s.AddDbContextFactory<ReadQueueTasksDbContext>(o =>
                            o.UseMySql(connectionString, MariaDbServerVersion.LatestSupportedServerVersion, oo => oo.UseReturningExtensions(useInject))
                                .AddInterceptors(cachedMaterialization));
                        s.AddDbContextFactory<QueueTasksDbContext>(o => o.UseMySql(connectionString, MariaDbServerVersion.LatestSupportedServerVersion));
                        break;
                }
            }

            return s;
        }
    }
}
