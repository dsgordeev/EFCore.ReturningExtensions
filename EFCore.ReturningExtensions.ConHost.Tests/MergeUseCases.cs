using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.Extensions;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.ConHost.Tests
{
    internal class MergeUseCases(IQueryable<QueueTask> readTasks)
    {
        public virtual IEnumerable<QueueTask> MergedFromEnumeratedSubquery() => readTasks
            .Merged(
                readTasks.Where(x => x.Args.Length < 10000).Select(x => new { x.Id, Name = x.Args }).OrderBy(x => x.Id).Take(2).AsEnumerable().AsQueryable(),
                u => u.Id,
                v => v.Id,
                z => z.SetProperty(q => q.Args, (u, v) => (u.Name + v.Args).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                z => z.SetProperty(q => q.Args, u => (u.Name + "_")).SetProperty(w => w.Results, w => w.Name).SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess).On(v => true),
                z => z.SetProperty(q => q.Args, v => (v.Args + "+").Substring(0, 10)).On(u => true),
                (u, v) => u
            ).ToList();

        public virtual IEnumerable<QueueTask> MergedFromSubquery() => readTasks
            .Merged(
                readTasks.Where(x => x.Args.Length < 10000).Select(x => new { x.Id, Name = x.Args }).OrderBy(x => x.Id).Take(2).AsQueryable(),
                u => u.Id,
                v => v.Id,
                z => z.SetProperty(q => q.Args, (u, v) => (u.Name + v.Args).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                z => z.SetProperty(q => q.Args, u => (u.Name + "_")).SetProperty(w => w.Results, w => w.Name).SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess).On(v => true),
                z => z.SetProperty(q => q.Args, v => (v.Args + "+").Substring(0, 10)).On(u => true),
                (u, v) => u
            ).ToList();

        public virtual IEnumerable<QueueTask> MergedFromCollection() => readTasks
            .Merged(
                new[] { new { Id = 1001L, Name = "V1" }, new { Id = 1002L, Name = "V2" } }.AsQueryable(),
                u => u.Id,
                v => v.Id,
                z => z.SetProperty(q => q.Args, (u, v) => (u.Name + v.Args).Substring(0, 10)).On((u, v) => u.Id == v.Id),
                z => z.SetProperty(q => q.Args, u => (u.Name + "_")).SetProperty(w => w.Results, w => w.Name).SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess).On(v => true),
                z => z.SetProperty(q => q.Args, v => (v.Args + "+").Substring(0, 10)).On(u => true),
                (u, v) => u
            ).ToList();

        public virtual IEnumerable<QueueTaskDto> MergedFromCollectionWithDelete() => readTasks
            .Merged(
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
            ).ToList();
    }
}