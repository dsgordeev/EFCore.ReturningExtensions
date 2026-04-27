using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;
using System.Reflection;
using EFCore.ReturningExtensions.NonQueryPatch.Expressions;

namespace EFCore.ReturningExtensions.Extensions;

public static class ReturningUpdateExpressionExtensions
{
    public static readonly MethodInfo UpdatedMethodInfo
        = typeof(ReturningUpdateExpressionExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(Updated) &&
                m.GetParameters()[2].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Func<,>));

    public static readonly MethodInfo Updated2MethodInfo
        = typeof(ReturningUpdateExpressionExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(Updated) &&
                m.GetParameters()[2].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Func<,,>));

    public static readonly MethodInfo InternalUpdatedMethodInfo
        = typeof(ReturningUpdateExpressionExtensions)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(InternalUpdated) &&
                m.GetParameters()[2].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Func<,>));

    public static readonly MethodInfo InternalUpdated2MethodInfo
        = typeof(ReturningUpdateExpressionExtensions)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(InternalUpdated) &&
                m.GetParameters()[2].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Func<,,>));

    public static IQueryable<TResult> Updated<TSource, TResult>(
        this IQueryable<TSource> source,
        Expression<Func<SetPropertyCalls<TSource>, SetPropertyCalls<TSource>>> setPropertyCalls,
        Expression<Func<TSource, TResult>> selector)
    {
        return source.InternalUpdated(setPropertyCalls, selector);
    }

    public static IQueryable<TResult> Updated<TSource, TResult>(
        this IQueryable<TSource> source,
        Expression<Func<SetPropertyCalls<TSource>, SetPropertyCalls<TSource>>> setPropertyCalls,
        Expression<Func<TSource, TSource, TResult>> selector)
    {
        return source.InternalUpdated(setPropertyCalls, selector);
    }

    internal static IQueryable<TResult> InternalUpdated<TSource, TResult>(
        this IQueryable<TSource> source,
        Expression<Func<SetPropertyCalls<TSource>, SetPropertyCalls<TSource>>> setPropertyCalls,
        Expression<Func<TSource, TResult>> selector)
    {
        var methodCallExpression = Expression.Call(
            method: InternalUpdatedMethodInfo.MakeGenericMethod(typeof(TSource), typeof(TResult)),
            arg0: source.Expression,
            arg1: setPropertyCalls,
            arg2: Expression.Quote(selector));

        return source.Provider is IAsyncQueryProvider provider
            ? provider.CreateQuery<TResult>(methodCallExpression)
            : throw new InvalidOperationException();
    }

    internal static IQueryable<TResult> InternalUpdated<TSource, TResult>(
        this IQueryable<TSource> source,
        Expression<Func<SetPropertyCalls<TSource>, SetPropertyCalls<TSource>>> setPropertyCalls,
        Expression<Func<TSource, TSource, TResult>> selector)
    {
        var methodCallExpression = Expression.Call(
            method: InternalUpdated2MethodInfo.MakeGenericMethod(typeof(TSource), typeof(TResult)),
            arg0: source.Expression,
            arg1: setPropertyCalls,
            arg2: Expression.Quote(selector));

        return source.Provider is IAsyncQueryProvider provider
            ? provider.CreateQuery<TResult>(methodCallExpression)
            : throw new InvalidOperationException();
    }
}