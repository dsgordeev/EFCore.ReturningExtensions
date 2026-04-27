using EFCore.ReturningExtensions.Expressions;

namespace EFCore.ReturningExtensions.SqlServer.Expressions;

internal static class ReturningMergeExpressionCache
{
    private static readonly Dictionary<Guid, ReturningMergeExpression> Dict = [];

    public static void Add(Guid key, ReturningMergeExpression expr) => Dict[key] = expr;

    public static ReturningMergeExpression? Get(Guid key) => Dict.Remove(key, out var expr) ? expr : null;
}