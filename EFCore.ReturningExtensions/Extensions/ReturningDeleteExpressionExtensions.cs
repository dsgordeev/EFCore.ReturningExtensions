using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Query;

namespace EFCore.ReturningExtensions.Extensions;

public static class ReturningDeleteExpressionExtensions
{
    public static readonly MethodInfo DeletedMethodInfo = typeof(ReturningDeleteExpressionExtensions).GetTypeInfo()
        .GetDeclaredMethod(nameof(Deleted))!;

    public static readonly MethodInfo InternalDeletedMethodInfo = typeof(ReturningDeleteExpressionExtensions).GetTypeInfo()
        .GetDeclaredMethod(nameof(InternalDeleted))!;

    public static IQueryable<TResult> Deleted<TSource, TResult>(
        this IQueryable<TSource> source,
        Expression<Func<TSource, TResult>> selector)
    {
        return source.InternalDeleted(selector);
    }

    internal static IQueryable<TResult> InternalDeleted<TSource, TResult>(
        this IQueryable<TSource> source,
        Expression<Func<TSource, TResult>> selector)
    {
        var methodCallExpression = Expression.Call(
            method: InternalDeletedMethodInfo.MakeGenericMethod(typeof(TSource), typeof(TResult)),
            arg0: source.Expression,
            arg1: Expression.Quote(selector));

        return source.Provider is IAsyncQueryProvider provider
            ? provider.CreateQuery<TResult>(methodCallExpression)
            : throw new InvalidOperationException();
    }
}