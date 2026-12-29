using EFCore.ReturningExtensions.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;
using System.Reflection;

namespace EFCore.ReturningExtensions.SqlServer.Query;

internal static class UpdateMethods
{
    internal static readonly MethodInfo BuildUpdateSettersNewArrayExpressionMethodInfo =
        typeof(UpdateMethods)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                         m.GetParameters()[0].ParameterType
                             .GetGenericArguments()[0]
                             .GetGenericArguments()[0]
                             .GetGenericTypeDefinition() == typeof(UpdateSettersBuilder<>))
            .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TSource>(
        Expression<Action<UpdateSettersBuilder<TSource>>> setPropertyCalls)
    {
        var setterBuilder = new UpdateSettersBuilder<TSource>();
        setPropertyCalls.Compile()(setterBuilder);
        return setterBuilder.BuildSettersExpression();
    }
}

internal static class MergeMethods
{
    internal static readonly MethodInfo BuildMergeUpdateSettersNewArrayExpressionMethodInfo = typeof(MergeMethods)
    .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
    .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                 m.GetParameters()[0].ParameterType
                     .GetGenericArguments()[0]
                     .GetGenericArguments()[0]
                     .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenMatch<,>))
    .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TSource, TTarget>(Expression<Action<MergeSettersBuilder.WhenMatch<TSource, TTarget>>> setPropertyCalls)
    {
        var setterBuilder = new MergeSettersBuilder.WhenMatch<TSource, TTarget>();
        setPropertyCalls.Compile()(setterBuilder);
        return setterBuilder.BuildSettersExpression();
    }

    internal static readonly MethodInfo BuildMergeUpdateSettersPredicateLambdaExpressionMethodInfo = typeof(MergeMethods)
        .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
        .Single(m => m.Name == nameof(BuildLambdaExpressionPredicate) &&
                     m.GetParameters()[0].ParameterType
                         .GetGenericArguments()[0]
                         .GetGenericArguments()[0]
                         .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenMatch<,>))
        .GetGenericMethodDefinition();

    private static LambdaExpression? BuildLambdaExpressionPredicate<TSource, TTarget>(Expression<Action<MergeSettersBuilder.WhenMatch<TSource, TTarget>>> setPropertyCalls)
    {
        var setterBuilder = new MergeSettersBuilder.WhenMatch<TSource, TTarget>();
        setPropertyCalls.Compile()(setterBuilder);
        return setterBuilder.BuildPredicate();
    }

    internal static readonly MethodInfo BuildMergeInsertSettersNewArrayExpressionMethodInfo = typeof(MergeMethods)
        .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
        .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                     m.GetParameters()[0].ParameterType
                         .GetGenericArguments()[0]
                         .GetGenericArguments()[0]
                         .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenNotMatchByTarget<,>))
        .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TSource, TTarget>(Expression<Action<MergeSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>>> setPropertyCalls)
    {
        var whenNotMatchedActionBuilder = new MergeSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>();
        setPropertyCalls.Compile()(whenNotMatchedActionBuilder);
        return whenNotMatchedActionBuilder.BuildSettersExpression();
    }

    internal static readonly MethodInfo BuildMergeDeleteSettersNewArrayExpressionMethodInfo = typeof(MergeMethods)
        .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
        .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                     m.GetParameters()[0].ParameterType
                         .GetGenericArguments()[0]
                         .GetGenericArguments()[0]
                         .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenNotMatchBySource<>))
        .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TTarget>(Expression<Action<MergeSettersBuilder.WhenNotMatchBySource<TTarget>>> setPropertyCalls)
    {
        var whenNotMatchedBySourceActionBuilder = new MergeSettersBuilder.WhenNotMatchBySource<TTarget>();
        setPropertyCalls.Compile()(whenNotMatchedBySourceActionBuilder);
        return whenNotMatchedBySourceActionBuilder.BuildSettersExpression();
    }
}

internal static class UpsertMethods
{
    internal static readonly MethodInfo BuildUpsertUpdateSettersNewArrayExpressionMethodInfo = typeof(UpsertMethods)
    .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
    .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                 m.GetParameters()[0].ParameterType
                     .GetGenericArguments()[0]
                     .GetGenericArguments()[0]
                     .GetGenericTypeDefinition() == typeof(UpsertSettersBuilder.WhenMatch<,>))
    .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TSource, TTarget>(Expression<Action<UpsertSettersBuilder.WhenMatch<TSource, TTarget>>> setPropertyCalls)
    {
        var setterBuilder = new UpsertSettersBuilder.WhenMatch<TSource, TTarget>();
        setPropertyCalls.Compile()(setterBuilder);
        return setterBuilder.BuildSettersExpression();
    }

    internal static readonly MethodInfo BuildUpsertUpdateSettersPredicateLambdaExpressionMethodInfo = typeof(UpsertMethods)
        .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
        .Single(m => m.Name == nameof(BuildLambdaExpressionPredicate) &&
                     m.GetParameters()[0].ParameterType
                         .GetGenericArguments()[0]
                         .GetGenericArguments()[0]
                         .GetGenericTypeDefinition() == typeof(UpsertSettersBuilder.WhenMatch<,>))
        .GetGenericMethodDefinition();

    private static LambdaExpression? BuildLambdaExpressionPredicate<TSource, TTarget>(Expression<Action<UpsertSettersBuilder.WhenMatch<TSource, TTarget>>> setPropertyCalls)
    {
        var setterBuilder = new UpsertSettersBuilder.WhenMatch<TSource, TTarget>();
        setPropertyCalls.Compile()(setterBuilder);
        return setterBuilder.BuildPredicate();
    }

    internal static readonly MethodInfo BuildUpsertInsertSettersNewArrayExpressionMethodInfo = typeof(UpsertMethods)
        .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
        .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                     m.GetParameters()[0].ParameterType
                         .GetGenericArguments()[0]
                         .GetGenericArguments()[0]
                         .GetGenericTypeDefinition() == typeof(UpsertSettersBuilder.WhenNotMatchByTarget<,>))
        .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TSource, TTarget>(Expression<Action<UpsertSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>>> setPropertyCalls)
    {
        var whenNotMatchedActionBuilder = new UpsertSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>();
        setPropertyCalls.Compile()(whenNotMatchedActionBuilder);
        return whenNotMatchedActionBuilder.BuildSettersExpression();
    }

    internal static readonly MethodInfo BuildUpsertDeleteSettersNewArrayExpressionMethodInfo = typeof(UpsertMethods)
        .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
        .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                     m.GetParameters()[0].ParameterType
                         .GetGenericArguments()[0]
                         .GetGenericArguments()[0]
                         .GetGenericTypeDefinition() == typeof(UpsertSettersBuilder.WhenNotMatchBySource<>))
        .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TTarget>(Expression<Action<UpsertSettersBuilder.WhenNotMatchBySource<TTarget>>> setPropertyCalls)
    {
        var whenNotMatchedBySourceActionBuilder = new UpsertSettersBuilder.WhenNotMatchBySource<TTarget>();
        setPropertyCalls.Compile()(whenNotMatchedBySourceActionBuilder);
        return whenNotMatchedBySourceActionBuilder.BuildSettersExpression();
    }
}
