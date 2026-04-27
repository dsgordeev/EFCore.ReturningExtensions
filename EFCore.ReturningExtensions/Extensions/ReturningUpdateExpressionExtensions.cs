using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Query;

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
                m.GetParameters()[1].ParameterType == typeof(IReadOnlyList<ITuple>) &&
                m.GetParameters()[2].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Func<,>));

    public static readonly MethodInfo InternalUpdated2MethodInfo
        = typeof(ReturningUpdateExpressionExtensions)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(InternalUpdated) &&
                m.GetParameters()[1].ParameterType == typeof(IReadOnlyList<ITuple>) &&
                m.GetParameters()[2].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Func<,,>));

    public static IQueryable<TResult> Updated<TSource, TResult>(
        this IQueryable<TSource> source,
        Action<UpdateSettersBuilder<TSource>> setPropertyCalls,
        Expression<Func<TSource, TResult>> selector)
    {
        var setterBuilder = new UpdateSettersBuilder<TSource>();
        setPropertyCalls(setterBuilder);
        var setters = setterBuilder.BuildSettersExpression();

        return source.InternalUpdated(setters, selector);
    }

    private static IQueryable<TResult> InternalUpdated<TSource, TResult>(
        this IQueryable<TSource> source,
        NewArrayExpression setters,
        Expression<Func<TSource, TResult>> selector)
    {
        var methodCallExpression = Expression.Call(
            method: InternalUpdatedMethodInfo.MakeGenericMethod(typeof(TSource), typeof(TResult)),
            arg0: source.Expression,
            arg1: setters,
            arg2: Expression.Quote(selector));

        return source.Provider is IAsyncQueryProvider provider
            ? provider.CreateQuery<TResult>(methodCallExpression)
            : throw new InvalidOperationException();
    }

    private static IQueryable<TResult> InternalUpdated<TSource, TResult>(
        this IQueryable<TSource> source,
        [NotParameterized] IReadOnlyList<ITuple> setters,
        Expression<Func<TSource, TResult>> selector)
        => throw new UnreachableException("Can't call this overload directly");

    public static IQueryable<TResult> Updated<TSource, TResult>(
        this IQueryable<TSource> source,
        Action<UpdateSettersBuilder<TSource>> setPropertyCalls,
        Expression<Func<TSource, TSource, TResult>> selector)
    {
        var setterBuilder = new UpdateSettersBuilder<TSource>();
        setPropertyCalls(setterBuilder);
        var setters = setterBuilder.BuildSettersExpression();

        return InternalUpdated(source, setters, selector);
    }

    private static IQueryable<TResult> InternalUpdated<TSource, TResult>(
        this IQueryable<TSource> source,
        NewArrayExpression setters,
        Expression<Func<TSource, TSource, TResult>> selector)
    {
        var methodCallExpression = Expression.Call(
            method: InternalUpdated2MethodInfo.MakeGenericMethod(typeof(TSource), typeof(TResult)),
            arg0: source.Expression,
            arg1: setters,
            arg2: Expression.Quote(selector));

        return source.Provider is IAsyncQueryProvider provider
            ? provider.CreateQuery<TResult>(methodCallExpression)
            : throw new InvalidOperationException();
    }

    private static IQueryable<TResult> InternalUpdated<TSource, TResult>(
        this IQueryable<TSource> source,
        [NotParameterized] IReadOnlyList<ITuple> setters,
        Expression<Func<TSource, TSource, TResult>> selector)
        => throw new UnreachableException("Can't call this overload directly");
}