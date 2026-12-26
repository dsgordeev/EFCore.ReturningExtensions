using static EFCore.ReturningExtensions.ConHost.Tests.Data.QueueTask;

namespace EFCore.ReturningExtensions.ConHost.Tests.Data
{
    public class QueueTask
    {
        public long Id { get; set; }

        public string Args { get; set; } = string.Empty;

        public string Results { get; set; } = string.Empty;

        public QueueTaskStatus Status { get; set; }

        public enum QueueTaskStatus
        {
            Pending,
            InProcess,
            Error,
            Completed
        }
    }

    public class MergeQueueTask
    {
        public long? Id { get; set; }

        public string? Args { get; set; } = string.Empty;

        public string? Results { get; set; } = string.Empty;

        public QueueTaskStatus? Status { get; set; }
    }
}