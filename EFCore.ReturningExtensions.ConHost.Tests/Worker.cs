using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.NonQueryPatch;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EFCore.ReturningExtensions.ConHost.Tests;

public class Worker(
    IDbContextFactory<ReadQueueTasksDbContext> readFactory,
    IDbContextFactory<QueueTasksDbContext> writeFactory,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        {
            await using var dataCtx = await writeFactory.CreateDbContextAsync(stoppingToken);

            await dataCtx.Set<QueueTask>().AddRangeAsync(
            [
                ..Enumerable.Range(1, 500).Select(x => new QueueTask{ Args = x.ToString(), Results = ""})
            ], stoppingToken);

            await dataCtx.SaveChangesAsync(stoppingToken);
        }

        var useCompiledQuery = configuration.GetValue<bool>("UseQueueCompiledQuery")!;
        var batchSize = configuration.GetValue<int>("BatchSize");

        await using var ctx = await readFactory.CreateDbContextAsync(stoppingToken);

        EF.CompileAsyncQuery<QueueTasksDbContext, int, QueueTask>(
                (x, size) =>
                    x.Tasks
                        .Where(z => z.Status == QueueTask.QueueTaskStatus.Error)
                        .Deleted(z => z))
            (ctx, 0);

        EF.CompileAsyncQuery<QueueTasksDbContext, int, QueueTask>(
                (x, size) =>
                    x.Tasks
                        .Where(z => z.Status == QueueTask.QueueTaskStatus.Error)
                        .Updated(z => z.SetProperty(w => w.Status, w => w.Status), z => z))
            (ctx, 0);

        var channel = Channel.CreateBounded<(long, string)>(new BoundedChannelOptions(batchSize)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true
        });

        _ = Task.Factory.StartNew(async s =>
        {
            var (reader, factory, token) = ((ChannelReader<(long, string)>, IDbContextFactory<QueueTasksDbContext>, CancellationToken))s!;

            await using var targetCtx = await factory.CreateDbContextAsync(token);

            try
            {
                await foreach (var (tId, tArgs) in reader.ReadAllAsync(CancellationToken.None))
                {
                    try
                    {
                        await targetCtx.Tasks.Where(x => x.Id == tId)
                            .ExecuteUpdateAsync(x => x
                                    .SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.Completed)
                                    .SetProperty(y => y.Results, t => ("Y(" + t.Args + ")").Substring(1, 10)),
                                CancellationToken.None);
                    }
                    catch (OperationCanceledException)
                    {
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }, (channel.Reader, writeFactory, stoppingToken), CancellationToken.None);

        static async IAsyncEnumerable<QueueTask> GetBatch(bool compiled, ReadQueueTasksDbContext ctx, int batchSize, [EnumeratorCancellation] CancellationToken t)
        {
            if (compiled)
            {
                var q = EF.CompileAsyncQuery<ReadQueueTasksDbContext, int, QueueTask>(
                    (x, size) =>
                        x.Tasks.Join(
                                x.Tasks
                                    .TagWith("locker")
                                    .Where(y => y.Status == QueueTask.QueueTaskStatus.Pending)
                                    .OrderBy(z => z.Id)
                                    .Take(size),
                                z => z.Id,
                                z => z.Id,
                                (z, y) => z)
                            .Updated(z => z.SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.InProcess), (z, w) => z));


                await foreach (var x in q(ctx, batchSize))
                {
                    yield return x;
                }
            }
            else
            {
                var innerQuery = ctx.Tasks.TagWith("cte")
                    .Where(y => y.Status == QueueTask.QueueTaskStatus.Pending)
                    .OrderBy(x => x.Id)
                    .Take(batchSize);

                var query = ctx.Tasks.TagWith("locker")
                    .Join(innerQuery,
                        x => x.Id,
                        x => x.Id,
                        (x, y) => x)
                    .Updated(x => x.SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.InProcess), (x, y) => x);


                await foreach (var x in query.AsAsyncEnumerable().WithCancellation(t))
                {
                    yield return x;
                }
            }
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var found = false;

                await foreach (var t in GetBatch(compiled: useCompiledQuery, ctx, batchSize, stoppingToken))
                {
                    found = true;

                    await channel.Writer.WriteAsync((t.Id, t.Args), stoppingToken);
                }

                if (!found)
                {
                    await Task.Delay(1000, CancellationToken.None);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        channel.Writer.Complete();
    }
}