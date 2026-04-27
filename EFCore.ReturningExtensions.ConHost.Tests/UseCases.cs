using EFCore.ReturningExtensions.ConHost.Tests.Data;
using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.NonQueryPatch;
using Microsoft.EntityFrameworkCore;

namespace EFCore.ReturningExtensions.ConHost.Tests;

internal class UseCases(IQueryable<QueueTask> readTasks, IQueryable<QueueTask> writeTasks)
{
    public virtual QueueTask UpdatedTask => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Pending)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Updated(x => x.SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.InProcess),
            x => x)
        .ToList()
        .First();

    public int ExecuteUpdate(QueueTask t) => writeTasks.Where(x => x.Id == t!.Id)
        .ExecuteUpdate(x => x
            .SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.Completed)
            .SetProperty(y => y.Results, y => "Y(" + y.Args + ")"));

    public virtual QueueTask DeletedTask => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Completed)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Deleted(x => x)
        .ToList()
        .First();

    public int CompletedTaskCount => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Completed)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Select(x => x)
        .ToList()
        .Count;

    public int ExecuteDelete(QueueTask t2) => writeTasks.Where(x => x.Id == t2.Id)
        .ExecuteDelete();
}

internal class UseCasesNew(IQueryable<QueueTask> readTasks, IQueryable<QueueTask> writeTasks)
{
    public virtual long? UpdatedTask => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Pending)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Updated(x => x.SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.InProcess),
            x => new QueueTask
            {
                Id = x.Id,
                Args = x.Args,
                Results = x.Args,
                Status = x.Status
            })
        .ToList()
        .FirstOrDefault()?.Id;

    public int ExecuteUpdate(long t) => writeTasks.Where(x => x.Id == t)
        .ExecuteUpdate(x => x
            .SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.Completed)
            .SetProperty(y => y.Results, y => "Y(" + y.Args + ")"));

    public virtual long? DeletedTask => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Completed)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Deleted(x => new QueueTask
        {
            Id = x.Id,
            Args = x.Args,
            Results = x.Args,
            Status = x.Status
        })
        .ToList()
        .FirstOrDefault()?.Id;

    public int CompletedTaskCount => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Completed)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Select(x => x)
        .ToList()
        .Count;

    public int ExecuteDelete(long t2) => writeTasks.Where(x => x.Id == t2)
        .ExecuteDelete();
}

internal class UseCasesInit(IQueryable<QueueTask> readTasks, IQueryable<QueueTask> writeTasks)
{
    public virtual long? UpdatedTask => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Pending)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Updated(x => x.SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.InProcess),
            x => new
            {
                Id = x.Id,
                Args = x.Args,
                Results = x.Args,
                Status = x.Status
            })
        .ToList()
        .FirstOrDefault()?.Id;

    public int ExecuteUpdate(long t) => writeTasks.Where(x => x.Id == t)
        .ExecuteUpdate(x => x
            .SetProperty(y => y.Status, _ => QueueTask.QueueTaskStatus.Completed)
            .SetProperty(y => y.Results, y => "Y(" + y.Args + ")"));

    public virtual long? DeletedTask => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Completed)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Deleted(x => new
        {
            Id = x.Id,
            Args = x.Args,
            Results = x.Args,
            Status = x.Status
        })
        .ToList()
        .FirstOrDefault()?.Id;

    public int CompletedTaskCount => readTasks
        .Join(readTasks
                .Where(y => y.Status == QueueTask.QueueTaskStatus.Completed)
                .OrderBy(x => x.Id)
                .Take(1),
            x => x.Id, x => x.Id, (x, y) => x)
        .Select(x => x)
        .ToList()
        .Count;

    public int ExecuteDelete(long t2) => writeTasks.Where(x => x.Id == t2)
        .ExecuteDelete();
}
