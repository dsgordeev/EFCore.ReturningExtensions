using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFCore.ReturningExtensions.ConHost.Tests.Data;

public class QueueTasksDbContext(DbContextOptions options) : DbContext(options)
{
    public IQueryable<QueueTask> Tasks => Set<QueueTask>().AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var isSql = Database.IsSqlServer();

        modelBuilder.ApplyConfiguration(new QueueTaskConfiguration(isSql));
    }

    public class Sql(DbContextOptions<Sql> options) : QueueTasksDbContext(options);

    public class Pg(DbContextOptions<Pg> options) : QueueTasksDbContext(options);

    public class Pg18(DbContextOptions<Pg18> options) : QueueTasksDbContext(options);

    public class Sqlite(DbContextOptions<Sqlite> options) : QueueTasksDbContext(options);

    public class MariaDb(DbContextOptions<MariaDb> options) : QueueTasksDbContext(options);

    public class QueueTaskConfiguration(bool isSql) : IEntityTypeConfiguration<QueueTask>
    {
        public void Configure(EntityTypeBuilder<QueueTask> builder)
        {
            builder.ToTable("QueueTask");

            builder
                .HasKey(x => x.Id);

            builder
                .Property(x => x.Args)
                .HasMaxLength(10);

            builder
                .Property(x => x.Results)
                .HasMaxLength(10);

            if (isSql)
            {
                builder
                    .Property(x => x.Status)
                    .HasConversion<string>()
                    .HasColumnType("varchar(10)")
                    .HasMaxLength(10);
            }
            else
            {
                builder
                    .Property(x => x.Status)
                    .HasConversion<string>()
                    .HasMaxLength(10);
            }

            if (isSql)
            {
                builder
                    .HasIndex(x => x.Id)
                    .HasFilter($"[Status] = '{QueueTask.QueueTaskStatus.Pending}'")
                    .HasDatabaseName("IX_QueueTask_Pending");
            }
        }
    }
}

public class ReadQueueTasksDbContext(DbContextOptions options) : QueueTasksDbContext(options)
{
    public new class Sql(DbContextOptions<Sql> options) : ReadQueueTasksDbContext(options);

    public new class Pg(DbContextOptions<Pg> options) : ReadQueueTasksDbContext(options);

    public new class Pg18(DbContextOptions<Pg18> options) : ReadQueueTasksDbContext(options);

    public new class Sqlite(DbContextOptions<Sqlite> options) : ReadQueueTasksDbContext(options);

    public new class MariaDb(DbContextOptions<MariaDb> options) : ReadQueueTasksDbContext(options);
}

public class MergeQueueTasksDbContext(DbContextOptions options) : QueueTasksDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var isSql = Database.IsSqlServer();

        modelBuilder.ApplyConfiguration(new MergeQueueTaskConfiguration(isSql));
    }

    public class MergeQueueTaskConfiguration(bool isSql) : IEntityTypeConfiguration<MergeQueueTask>
    {
        public void Configure(EntityTypeBuilder<MergeQueueTask> builder)
        {
            builder.ToTable("QueueTask");

            builder.HasNoKey();

            builder
                .Property(x => x.Id)
                .IsRequired(false);

            builder
                .Property(x => x.Args)
                .IsRequired(false)
                .HasMaxLength(10);

            builder
                .Property(x => x.Results)
                .IsRequired(false)
                .HasMaxLength(10);

            if (isSql)
            {
                builder
                    .Property(x => x.Status)
                    .HasConversion<string>()
                    .HasColumnType("varchar(10)")
                    .IsRequired(false)
                    .HasMaxLength(10);
            }
            else
            {
                builder
                    .Property(x => x.Status)
                    .HasConversion<string>()
                    .IsRequired(false)
                    .HasMaxLength(10);
            }
        }
    }

    public new class Sql(DbContextOptions<Sql> options) : MergeQueueTasksDbContext(options);

    public new class Pg(DbContextOptions<Pg> options) : MergeQueueTasksDbContext(options);

    public new class Pg18(DbContextOptions<Pg18> options) : MergeQueueTasksDbContext(options);

    public new class Sqlite(DbContextOptions<Sqlite> options) : MergeQueueTasksDbContext(options);

    public new class MariaDb(DbContextOptions<MariaDb> options) : MergeQueueTasksDbContext(options);

}
