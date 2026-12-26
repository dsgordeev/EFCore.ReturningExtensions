using System.Collections.Concurrent;
using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EFCore.ReturningExtensions.ConHost.Tests.Interceptors;

public class LockHintsCommandInterceptor : DbCommandInterceptor
{
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        ManipulateCommand(command);

        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        ManipulateCommand(command);

        return new ValueTask<InterceptionResult<DbDataReader>>(result);
    }

    private static void ManipulateCommand(DbCommand command)
    {
        if (!command.CommandText.StartsWith("-- locker", StringComparison.Ordinal))
        {
            return;
        }

        command.CommandText = Cache.GetOrAdd(Regex.Replace(command.CommandText, "(FROM\\s+\\[[\\w+\\.\\s]+\\]\\s+AS\\s+\\[[\\w+\\.\\s]+\\])", "$1 -- locker-position"), Modify);
    }

    private static readonly ConcurrentDictionary<string, string> Cache = [];

    private static string Modify(string text)
    {
        const string suffix = " -- locker-position";
        const string replacement = " WITH (UPDLOCK, READPAST)";

        var indices = new List<int>();
        for (var i = text.IndexOf(suffix, StringComparison.Ordinal);
             i >= 0;
             i = text.IndexOf(suffix, i + suffix.Length, StringComparison.Ordinal))
        {
            indices.Add(i);
        }

        if (indices.Count == 0)
        {
            return text;
        }

        var newLength = text.Length - indices.Count * suffix.Length + indices.Count * replacement.Length;
        var newText = string.Create(
            newLength,
            (text, indices, suffix, replacement),
            static (span, state) =>
            {
                var (src, idxs, suf, rep) = state;
                var sufSpan = suf.AsSpan();
                var repSpan = rep.AsSpan();

                var srcPos = 0;
                var dstPos = 0;

                foreach (var idx in idxs)
                {
                    var unchanged = src.AsSpan(srcPos, idx - srcPos);
                    unchanged.CopyTo(span[dstPos..]);
                    dstPos += unchanged.Length;

                    repSpan.CopyTo(span[dstPos..]);
                    dstPos += repSpan.Length;

                    srcPos = idx + sufSpan.Length;
                }

                var tail = src.AsSpan(srcPos);
                tail.CopyTo(span[dstPos..]);
            });

        return newText;
    }
}