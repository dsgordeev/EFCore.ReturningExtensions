using EFCore.ReturningExtensions.ConHost.Tests;
using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var c = new ConfigurationBuilder()
    .AddUserSecrets(typeof(Program).Assembly)
    .Build();

var useQueue = c.GetValue<bool>("UseQueue")!;
if (!useQueue)
{
    var useInject = c.GetValue<bool>("UseInject")!;

    var s = new ServiceCollection();
    s.AddDbContexts(c, useInject);
    var sp = s.BuildServiceProvider();

    var skipMerge = new HashSet<string> { "Sqlite", "MariaDb" };

    foreach (var key in new[] { //"Sql", 
                  "Pg", //"Pg18", "Sqlite", "MariaDb"
             })
    {
        try
        {
            var read = sp.GetRequiredService<Func<string, ReadQueueTasksDbContext>>()(key);
            var write = sp.GetRequiredService<Func<string, QueueTasksDbContext>>()(key);
            var merge = sp.GetRequiredService<Func<string, MergeQueueTasksDbContext>>()(key);

            {
                write.Set<QueueTask>().ExecuteDelete();
                write.Set<QueueTask>().Add(new QueueTask() { Args = "", Results = "" });
                write.SaveChanges();

                var u = new UseCases(read.Tasks, write.Tasks);

                var t = u.UpdatedTask;
                var i = u.ExecuteUpdate(t);
                var i3 = u.CompletedTaskCount;
                var t2 = u.DeletedTask;
                var i2 = u.ExecuteDelete(t2);

                Console.WriteLine($"{key}: {i} {i2} {i3}");
            }
            {
                write.Set<QueueTask>().Add(new QueueTask { Args = "", Results = "" });
                write.SaveChanges();

                var u = new UseCasesNew(read.Tasks, write.Tasks);

                var t = u.UpdatedTask;
                var i = u.ExecuteUpdate(t.GetValueOrDefault());
                var i3 = u.CompletedTaskCount;
                var t2 = u.DeletedTask;
                var i2 = u.ExecuteDelete(t2.GetValueOrDefault());

                Console.WriteLine($"New {key}: {i} {i2} {i3}");
            }
            {
                write.Set<QueueTask>().Add(new QueueTask() { Args = "", Results = "" });
                write.SaveChanges();

                var u = new UseCasesInit(read.Tasks, write.Tasks);

                var t = u.UpdatedTask;
                var i = u.ExecuteUpdate(t.GetValueOrDefault());
                var i3 = u.CompletedTaskCount;
                var t2 = u.DeletedTask;
                var i2 = u.ExecuteDelete(t2.GetValueOrDefault());

                Console.WriteLine($"Init {key}: {i} {i2} {i3}");
            }
            if (!skipMerge.Contains(key))
            {
                var u = new MergeUseCases(read.Tasks);

                var i = u.MergedFromSubquery().ToArray().Length;
                var i2 = u.MergedFromEnumeratedSubquery().Count();
                var i3 = u.MergedFromCollection().Count();
                var i4 = u.MergedFromCollectionWithDelete().Count();

                Console.WriteLine($"Merge {key}: {i} {i2} {i3} {i4}");
            }
            if (!skipMerge.Contains(key))
            {
                var u = new CompiledMergeUseCases(read);

                var i = u.MergedFromSubquery().ToArray();
                var i2 = u.MergedFromCollection().ToList();
                var i3 = u.MergedFromCollectionWithDelete().ToList();

                Console.WriteLine($"Compiled Merge {key}: {i.Length} {i2.Count} {i3.Count}");
            }
            if (!skipMerge.Contains(key))
            {
                write.Set<QueueTask>().ExecuteDelete();
                write.Add(new QueueTask
                {
                    Args = "Deleted",
                    Results = "",
                    Status = QueueTask.QueueTaskStatus.Pending
                });
                write.Add(new QueueTask
                {
                    Args = "Deleted",
                    Results = "",
                    Status = QueueTask.QueueTaskStatus.Completed
                });
                write.SaveChanges();
                
                var items = merge.Set<MergeQueueTask>().ToList();
                var updated = items.First(x => x.Status == QueueTask.QueueTaskStatus.Pending);
                var uId = updated.Id!.Value;
                var deleted = items.First(x => x.Status == QueueTask.QueueTaskStatus.Completed);
                var dId = deleted.Id;

                var a = merge.Set<MergeQueueTask>()
                    .Merged(
                        new[] { new { Id = 1000L, Name = "Insert" }, new { Id = uId, Name = "U" } }.AsQueryable(),
                        u => u.Id,
                        v => v.Id,
                        z => z.SetProperty(q => q.Args, (u, v) => (u.Name + "!")).On((u, v) => u.Id == v.Id),
                        z => z.SetProperty(q => q.Args, u => (u.Name + "_")).SetProperty(w => w.Results, w => w.Name).SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess).On(v => true),
                        z => z.Delete().On(u => true),
                        (u, v) => new
                        {
                            nId = u.Id,
                            N = u.Args,
                            pId = v.Id,
                            P = v.Args
                        }
                    ).ToList();

                var u = a.First(x => x.nId == uId && x.N == "U!");
                var d = a.First(x => x.pId == dId);
                var i = a.First(x => x.N == "Insert_");
                Console.WriteLine($"Merge {key}: {u != null!} {d != null!} {i != null!}");
            }
            {
                write.Set<QueueTask>().ExecuteDelete();
                write.Set<QueueTask>().Add(new QueueTask() { Args = "", Results = "" });
                write.SaveChanges();
                var id = write.Set<QueueTask>().Select(x => x.Id).First();

                var u = new UpsertUseCases(read.Tasks);

                var t = u.UpsertedFromCollection(id).ToArray();

                Console.WriteLine($"Upsert {key}: {t.Length}");
            }

            Console.WriteLine();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{key}: {ex}");
            Console.WriteLine();
        }
    }
}
else
{
    await Host.CreateDefaultBuilder(args)
        .ConfigureLogging((_, logging) =>
        {
            logging
                .AddFilter("Default", LogLevel.Information)
                .AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Information);
        })
        .ConfigureAppConfiguration(x => { x.AddUserSecrets(typeof(Program).Assembly); })
        .ConfigureServices((h, x) =>
        {
            var useInject = h.Configuration.GetValue<bool>("UseInject")!;
            x.AddDbContexts(h.Configuration, useInject);
            x.AddHostedService<Worker>();
        })
        .Build()
        .RunAsync(new CancellationTokenSource().Token);
}