using EFCore.ReturningExtensions.ConHost.Tests.Data;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EFCore.ReturningExtensions.ConHost.Tests.Interceptors;

public class CachedMaterializationInterceptor(int capacity) : IMaterializationInterceptor
{
    private readonly QueueTask[] _cache = [.. Enumerable.Range(1, capacity).Select(_ => new QueueTask())];
    private int _index;

    public InterceptionResult<object> CreatingInstance(MaterializationInterceptionData materializationData, InterceptionResult<object> result)
    {
        if (materializationData.EntityType.ClrType == typeof(QueueTask))
        {
            return InterceptionResult<object>.SuppressWithResult(_cache[_index = (_index + 1) % _cache.Length]);
        }

        return result;
    }
}