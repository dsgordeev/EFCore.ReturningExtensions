using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using EFCore.ReturningExtensions.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace EFCore.ReturningExtensions.Extensions;

public static class ReturningUpsertExpressionExtensions
{
    public static readonly MethodInfo UpsertedQueryableMethodInfo
        = typeof(ReturningUpsertExpressionExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(Upserted) &&
                m.GetParameters()[1].ParameterType.IsGenericType &&
                m.GetParameters()[1].ParameterType.GetGenericTypeDefinition() == typeof(IQueryable<>) &&
                m.GetParameters()[4].ParameterType.GetGenericTypeDefinition() == typeof(Action<>) &&
                m.GetParameters()[7].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() ==
                typeof(Func<,>));

    public static readonly MethodInfo Upserted2QueryableMethodInfo
        = typeof(ReturningUpsertExpressionExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(Upserted) &&
                m.GetParameters()[1].ParameterType.IsGenericType &&
                m.GetParameters()[1].ParameterType.GetGenericTypeDefinition() == typeof(IQueryable<>) &&
                m.GetParameters()[4].ParameterType.GetGenericTypeDefinition() == typeof(Action<>) &&
                m.GetParameters()[7].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() ==
                typeof(Func<,,>));

    public static readonly MethodInfo InternalUpsertedQueryableMethodInfo
        = typeof(ReturningUpsertExpressionExtensions)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(Upserted) &&
                m.GetParameters()[1].ParameterType.IsGenericType &&
                m.GetParameters()[1].ParameterType.GetGenericTypeDefinition() == typeof(IQueryable<>) &&
                m.GetParameters()[4].ParameterType == typeof(IReadOnlyList<ITuple>) &&
                m.GetParameters()[10].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() ==
                typeof(Func<,>));

    public static readonly MethodInfo InternalUpserted2QueryableMethodInfo
        = typeof(ReturningUpsertExpressionExtensions)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m =>
                m.Name == nameof(Upserted) &&
                m.GetParameters()[1].ParameterType.IsGenericType &&
                m.GetParameters()[1].ParameterType.GetGenericTypeDefinition() == typeof(IQueryable<>) &&
                m.GetParameters()[4].ParameterType == typeof(IReadOnlyList<ITuple>) &&
                m.GetParameters()[10].ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() ==
                typeof(Func<,,>));

    public static IQueryable<TResult> Upserted<TSource, TMatchKey, TTarget, TResult>(
        this IQueryable<TTarget> target,
        IQueryable<TSource> source,
        Expression<Func<TTarget, TMatchKey>> targetKey,
        Expression<Func<TSource, TMatchKey>> sourceKey,
        Action<UpsertSettersBuilder.WhenMatch<TSource, TTarget>> whenMatched,
        Action<UpsertSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>> whenNotMatched,
        Action<UpsertSettersBuilder.WhenNotMatchBySource<TTarget>> whenNotMatchedBySource,
        Expression<Func<TTarget, TResult>> selector)
    {
        var whenMatchedActionBuilder = new UpsertSettersBuilder.WhenMatch<TSource, TTarget>();
        whenMatched(whenMatchedActionBuilder);
        var whenMatchedAction = whenMatchedActionBuilder.BuildSettersExpression();
        var whenMatchedCondition = (Expression<Func<TSource, TTarget, bool>>?)whenMatchedActionBuilder.BuildPredicate();
        whenMatchedCondition ??= (_, _) => true; 

        var whenNotMatchedActionBuilder = new UpsertSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>();
        whenNotMatched(whenNotMatchedActionBuilder);
        var whenNotMatchedAction = whenNotMatchedActionBuilder.BuildSettersExpression();
        var whenNotMatchedCondition = (Expression<Func<TSource, bool>>?)whenNotMatchedActionBuilder.BuildPredicate();
        whenNotMatchedCondition ??= _ => true;

        var whenNotMatchedBySourceActionBuilder = new UpsertSettersBuilder.WhenNotMatchBySource<TTarget>();
        whenNotMatchedBySource(whenNotMatchedBySourceActionBuilder);
        var whenNotMatchedBySourceAction = whenNotMatchedBySourceActionBuilder.BuildSettersExpression();
        var whenNotMatchedBySourceCondition = (Expression<Func<TTarget, bool>>?)whenNotMatchedBySourceActionBuilder.BuildPredicate();
        whenNotMatchedBySourceCondition ??= _ => true;

        var methodCallExpression = Expression.Call(
            method: InternalUpsertedQueryableMethodInfo.MakeGenericMethod(typeof(TSource), typeof(TMatchKey), typeof(TTarget), typeof(TResult)),
            target.Expression,
            source.Expression,
            Expression.Quote(targetKey),
            Expression.Quote(sourceKey),
            whenMatchedAction,
            Expression.Quote(whenMatchedCondition),
            whenNotMatchedAction,
            Expression.Quote(whenNotMatchedCondition),
            whenNotMatchedBySourceAction,
            Expression.Quote(whenNotMatchedBySourceCondition),
            Expression.Quote(selector));

        return target.Provider is IAsyncQueryProvider provider
            ? provider.CreateQuery<TResult>(methodCallExpression)
            : throw new InvalidOperationException();
    }

    public static IQueryable<TResult> Upserted<TTarget, TSource, TMatchKey, TResult>(
        this IQueryable<TTarget> target,
        IQueryable<TSource> source,
        Expression<Func<TTarget, TMatchKey>> targetKey,
        Expression<Func<TSource, TMatchKey>> sourceKey,
        Action<UpsertSettersBuilder.WhenMatch<TSource, TTarget>> whenMatched,
        Action<UpsertSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>> whenNotMatched,
        Action<UpsertSettersBuilder.WhenNotMatchBySource<TTarget>> whenNotMatchedBySource,
        Expression<Func<TTarget, TTarget, TResult>> selector)
    {
        var whenMatchedActionBuilder = new UpsertSettersBuilder.WhenMatch<TSource, TTarget>();
        whenMatched(whenMatchedActionBuilder);
        var whenMatchedAction = whenMatchedActionBuilder.BuildSettersExpression();
        var whenMatchedCondition = (Expression<Func<TSource, TTarget, bool>>?)whenMatchedActionBuilder.BuildPredicate();
        whenMatchedCondition ??= (_, _) => true;

        var whenNotMatchedActionBuilder = new UpsertSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>();
        whenNotMatched(whenNotMatchedActionBuilder);
        var whenNotMatchedAction = whenNotMatchedActionBuilder.BuildSettersExpression();
        var whenNotMatchedCondition = (Expression<Func<TSource, bool>>?)whenNotMatchedActionBuilder.BuildPredicate();
        whenNotMatchedCondition ??= _ => true;

        var whenNotMatchedBySourceActionBuilder = new UpsertSettersBuilder.WhenNotMatchBySource<TTarget>();
        whenNotMatchedBySource(whenNotMatchedBySourceActionBuilder);
        var whenNotMatchedBySourceAction = whenNotMatchedBySourceActionBuilder.BuildSettersExpression();
        var whenNotMatchedBySourceCondition = (Expression<Func<TTarget, bool>>?)whenNotMatchedBySourceActionBuilder.BuildPredicate();
        whenNotMatchedBySourceCondition ??= _ => true;

        var methodCallExpression = Expression.Call(
            method: InternalUpserted2QueryableMethodInfo.MakeGenericMethod(typeof(TSource), typeof(TMatchKey), typeof(TTarget), typeof(TResult)),
            target.Expression,
            source.Expression,
            Expression.Quote(targetKey),
            Expression.Quote(sourceKey),
            whenMatchedAction,
            Expression.Quote(whenMatchedCondition),
            whenNotMatchedAction,
            Expression.Quote(whenNotMatchedCondition),
            whenNotMatchedBySourceAction,
            Expression.Quote(whenNotMatchedBySourceCondition),
            Expression.Quote(selector));

        return target.Provider is IAsyncQueryProvider provider
            ? provider.CreateQuery<TResult>(methodCallExpression)
            : throw new InvalidOperationException();
    }

    private static IQueryable<TResult> Upserted<TSource, TMatchKey, TTarget, TResult>(
        this IQueryable<TTarget> target,
        IQueryable<TSource> source,
        Expression<Func<TTarget, TMatchKey>> targetKey,
        Expression<Func<TSource, TMatchKey>> sourceKey,
        [NotParameterized] IReadOnlyList<ITuple> whenMatchedAction,
        Expression<Func<TSource, TTarget, bool>> whenMatchedCondition,
        [NotParameterized] IReadOnlyList<ITuple> whenNotMatchedAction,
        Expression<Func<TSource, bool>> whenNotMatchedSourceCondition,
        [NotParameterized] IReadOnlyList<ITuple> whenNotMatchedBySourceAction,
        Expression<Func<TTarget, bool>> whenNotMatchedTargetCondition,
        Expression<Func<TTarget, TResult>> selector)
        => throw new UnreachableException("Can't call this overload directly");

    private static IQueryable<TResult> Upserted<TSource, TMatchKey, TTarget, TResult>(
        this IQueryable<TTarget> target,
        IQueryable<TSource> source,
        Expression<Func<TTarget, TMatchKey>> targetKey,
        Expression<Func<TSource, TMatchKey>> sourceKey,
        [NotParameterized] IReadOnlyList<ITuple> whenMatchedAction,
        Expression<Func<TSource, TTarget, bool>> whenMatchedCondition,
        [NotParameterized] IReadOnlyList<ITuple> whenNotMatchedAction,
        Expression<Func<TSource, bool>> whenNotMatchedSourceCondition,
        [NotParameterized] IReadOnlyList<ITuple> whenNotMatchedBySourceAction,
        Expression<Func<TTarget, bool>> whenNotMatchedTargetCondition,
        Expression<Func<TTarget, TTarget, TResult>> selector)
        => throw new UnreachableException("Can't call this overload directly");
}
