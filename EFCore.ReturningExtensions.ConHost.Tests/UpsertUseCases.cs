using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.Extensions;

namespace EFCore.ReturningExtensions.ConHost.Tests
{
    internal class UpsertUseCases(IQueryable<QueueTask> readTasks)
    {
        public virtual IEnumerable<QueueTask> UpsertedFromCollection(long id) => readTasks
            .Upserted(
                new[] { new { Id = id, Args = "V1", Results = "", Status = QueueTask.QueueTaskStatus.Pending }, new { Id = 1002L, Args = "V2", Results = "", Status = QueueTask.QueueTaskStatus.Pending } }.AsQueryable(),
                u => u.Id,
                v => v.Id,
                z => z
                    .SetProperty(q => q.Args, (u, v) => (u.Args + "_"))
                    .SetProperty(w => w.Results, (u, v) => u.Args)
                    .SetProperty(w => w.Status, (u, v) => QueueTask.QueueTaskStatus.InProcess)
                    .On((u, v) => u.Id == v.Id),
                z => z
                    .SetProperty(q => q.Args, u => (u.Args + "_"))
                    .SetProperty(w => w.Results, w => w.Args)
                    .SetProperty(w => w.Status, w => QueueTask.QueueTaskStatus.InProcess)
                    .On(v => true),
                z => z
                    .SetProperty(q => q.Args, v => (v.Args + "+").Substring(0, 10))
                    .On(u => false),
                (u, v) => u
            ).ToList();
    }
}