using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.Extensions;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.ConHost.Tests
{
    internal class CompiledMergeUseCases(ReadQueueTasksDbContext db)
    {
        public virtual IEnumerable<QueueTask> MergedFromCollection() =>
            EF.CompileQuery<ReadQueueTasksDbContext, int, QueueTask>(
                (xx, size) =>
                    xx.Tasks.Merged(
                        new[] { new { Id = 1001L, Name = "V1" }, new { Id = 1002L, Name = "V2" } }.AsQueryable(),
                        u => u.Id,
                        v => v.Id,
                        z => z.SetProperty(q => q.Args, (u, v) => (u.Name + v.Args).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                        z => z.SetProperty(q => q.Args, u => (u.Name + "_")).SetProperty(w => w.Results, w => w.Name).SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess).On(v => true),
                        z => z.SetProperty(q => q.Args, v => (v.Args + "+").Substring(0, 10)).On(u => true),
                        (u, v) => u
                    )
            )(db, 2);

        public virtual IEnumerable<QueueTask> MergedFromSubquery() =>
            EF.CompileQuery<ReadQueueTasksDbContext, int, QueueTask>(
                (xx, size) =>
                    xx.Tasks.Merged(
                        xx.Tasks.Where(x => x.Args.Length < 10000).Select(x => new { x.Id, Name = x.Args }).OrderBy(x => x.Id).Take(size),
                        u => u.Id,
                        v => v.Id,
                        z => z.SetProperty(q => q.Args, (u, v) => (u.Name + v.Args).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                        z => z.SetProperty(q => q.Args, u => (u.Name + "_")).SetProperty(w => w.Results, w => w.Name).SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess).On(v => true),
                        z => z.SetProperty(q => q.Args, v => (v.Args + "+").Substring(0, 10)).On(u => true),
                        (u, v) => u
                    )
            )(db, 2);

        public virtual IEnumerable<QueueTaskDto> MergedFromCollectionWithDelete() =>
            EF.CompileQuery<ReadQueueTasksDbContext, int, QueueTaskDto>(
                (xx, size) =>
                    xx.Tasks.Merged(
                        new[] { new { Id = 1001L, Name = "V1" }, new { Id = 1002L, Name = "V2" } }.AsQueryable(),
                        u => u.Id,
                        v => v.Id,
                        z => z.Delete().On((u, v) => u.Id == v.Id),
                        z => z.SetProperty(q => q.Args, u => (u.Name + "_")).SetProperty(w => w.Results, w => w.Name).SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess).On(v => true),
                        z => z.Delete().On(u => true),
                        (u, v) => new QueueTaskDto
                        {
                            Ids = Convert.ToString(u.Id) + " -> " + Convert.ToString(v.Id),
                            Args2 = u.Args + " -> " + v.Args
                        }
                    )
            )(db, 2);
    }

    internal class QueueTaskDto
    {
        public string? Ids { get; set; }
        public string? Args2 { get; set; }
    }
}