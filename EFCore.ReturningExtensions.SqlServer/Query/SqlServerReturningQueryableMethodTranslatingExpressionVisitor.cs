using EFCore.ReturningExtensions.Expressions;
using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.NonQueryPatch.Expressions;
using EFCore.ReturningExtensions.SqlServer.Expressions;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.SqlServer.Query.Internal;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using EFCore.ReturningExtensions.NonQueryPatch.SqlServer.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using ReturningQueryableMethodTranslatingExpressionVisitor = EFCore.ReturningExtensions.SqlServer.Query.SqlServerReturningQueryMethodTranslatingExpressionVisitor;

namespace EFCore.ReturningExtensions.SqlServer.Query;

internal class SqlServerReturningQueryableMethodTranslatingExpressionVisitorFactory
    : IQueryableMethodTranslatingExpressionVisitorFactory
{
    private readonly QueryableMethodTranslatingExpressionVisitorDependencies _dependencies;
    private readonly RelationalQueryableMethodTranslatingExpressionVisitorDependencies _relationalDependencies;
    private readonly IRelationalTypeMappingSource _typeMappingSource;
    private readonly IModel _model;

    public SqlServerReturningQueryableMethodTranslatingExpressionVisitorFactory(
        QueryableMethodTranslatingExpressionVisitorDependencies dependencies,
        RelationalQueryableMethodTranslatingExpressionVisitorDependencies relationalDependencies,
        IRelationalTypeMappingSource typeMappingSource,
        IModel model)
    {
        _dependencies = dependencies;
        _relationalDependencies = relationalDependencies;
        _typeMappingSource = typeMappingSource;
        _model = model;
    }

    public QueryableMethodTranslatingExpressionVisitor Create(QueryCompilationContext queryCompilationContext)
    {
        var sqlServerQueryCompilationContext =
            (SqlServerQueryCompilationContext)queryCompilationContext;

        return new SqlServerReturningQueryMethodTranslatingExpressionVisitor(
            _dependencies,
            _relationalDependencies,
            sqlServerQueryCompilationContext,
            _typeMappingSource,
            _model);
    }
}

internal class SqlServerReturningQueryMethodTranslatingExpressionVisitor
    : SqlServerQueryableMethodTranslatingExpressionVisitorPatch
{
    private readonly IRelationalTypeMappingSource _typeMappingSource;

    public SqlServerReturningQueryMethodTranslatingExpressionVisitor(
        QueryableMethodTranslatingExpressionVisitorDependencies dependencies,
        RelationalQueryableMethodTranslatingExpressionVisitorDependencies relationalDependencies,
        QueryCompilationContext queryCompilationContext,
        IRelationalTypeMappingSource typeMappingSource,
        IModel model)
        : base(dependencies, relationalDependencies, queryCompilationContext, model)
    {
        _typeMappingSource = typeMappingSource;
    }

    public SqlServerReturningQueryMethodTranslatingExpressionVisitor(
        SqlServerQueryableMethodTranslatingExpressionVisitor parentVisitor)
        : base(parentVisitor)
    {
        _typeMappingSource = ((SqlServerReturningQueryMethodTranslatingExpressionVisitor)parentVisitor)
            ._typeMappingSource;
    }

    private static readonly MethodInfo BuildUpdateSettersNewArrayExpressionMethodInfo =
        typeof(ReturningQueryableMethodTranslatingExpressionVisitor)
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

    private static readonly MethodInfo BuildMergeUpdateSettersNewArrayExpressionMethodInfo =
        typeof(ReturningQueryableMethodTranslatingExpressionVisitor)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                         m.GetParameters()[0].ParameterType
                             .GetGenericArguments()[0]
                             .GetGenericArguments()[0]
                             .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenMatch<,>))
            .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TSource, TTarget>(
        Expression<Action<MergeSettersBuilder.WhenMatch<TSource, TTarget>>> setPropertyCalls)
    {
        var setterBuilder = new MergeSettersBuilder.WhenMatch<TSource, TTarget>();
        setPropertyCalls.Compile()(setterBuilder);
        return setterBuilder.BuildSettersExpression();
    }

    private static readonly MethodInfo BuildMergeUpdateSettersPredicateLambdaExpressionMethodInfo =
        typeof(ReturningQueryableMethodTranslatingExpressionVisitor)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m => m.Name == nameof(BuildLambdaExpressionPredicate) &&
                         m.GetParameters()[0].ParameterType
                             .GetGenericArguments()[0]
                             .GetGenericArguments()[0]
                             .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenMatch<,>))
            .GetGenericMethodDefinition();

    private static LambdaExpression? BuildLambdaExpressionPredicate<TSource, TTarget>(
        Expression<Action<MergeSettersBuilder.WhenMatch<TSource, TTarget>>> setPropertyCalls)
    {
        var setterBuilder = new MergeSettersBuilder.WhenMatch<TSource, TTarget>();
        setPropertyCalls.Compile()(setterBuilder);
        return setterBuilder.BuildPredicate();
    }

    private static readonly MethodInfo BuildMergeInsertSettersNewArrayExpressionMethodInfo =
        typeof(ReturningQueryableMethodTranslatingExpressionVisitor)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                         m.GetParameters()[0].ParameterType
                             .GetGenericArguments()[0]
                             .GetGenericArguments()[0]
                             .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenNotMatchByTarget<,>))
            .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TSource, TTarget>(
        Expression<Action<MergeSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>>> setPropertyCalls)
    {
        var whenNotMatchedActionBuilder = new MergeSettersBuilder.WhenNotMatchByTarget<TSource, TTarget>();
        setPropertyCalls.Compile()(whenNotMatchedActionBuilder);
        return whenNotMatchedActionBuilder.BuildSettersExpression();
    }

    private static readonly MethodInfo BuildMergeDeleteSettersNewArrayExpressionMethodInfo =
        typeof(ReturningQueryableMethodTranslatingExpressionVisitor)
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(m => m.Name == nameof(BuildNewArrayExpression) &&
                         m.GetParameters()[0].ParameterType
                             .GetGenericArguments()[0]
                             .GetGenericArguments()[0]
                             .GetGenericTypeDefinition() == typeof(MergeSettersBuilder.WhenNotMatchBySource<>))
            .GetGenericMethodDefinition();

    private static NewArrayExpression BuildNewArrayExpression<TTarget>(
        Expression<Action<MergeSettersBuilder.WhenNotMatchBySource<TTarget>>> setPropertyCalls)
    {
        var whenNotMatchedBySourceActionBuilder = new MergeSettersBuilder.WhenNotMatchBySource<TTarget>();
        setPropertyCalls.Compile()(whenNotMatchedBySourceActionBuilder);
        return whenNotMatchedBySourceActionBuilder.BuildSettersExpression();
    }

    protected override Expression VisitMethodCall(MethodCallExpression methodCallExpression)
    {
        var method = methodCallExpression.Method;
        if (method.DeclaringType == typeof(ReturningUpdateExpressionExtensions))
        {
            var source = Visit(methodCallExpression.Arguments[0]);
            if (source is ShapedQueryExpression shapedQueryExpression)
            {
                var genericMethod = method.IsGenericMethod ? method.GetGenericMethodDefinition() : null;
                switch (method.Name)
                {
                    case var x
                        when x == ReturningUpdateExpressionExtensions.InternalUpdatedMethodInfo.Name
                             && genericMethod == ReturningUpdateExpressionExtensions.InternalUpdatedMethodInfo
                             || x == ReturningUpdateExpressionExtensions.InternalUpdated2MethodInfo.Name
                             && genericMethod == ReturningUpdateExpressionExtensions.InternalUpdated2MethodInfo
                             || x == ReturningUpdateExpressionExtensions.UpdatedMethodInfo.Name
                             && genericMethod == ReturningUpdateExpressionExtensions.UpdatedMethodInfo
                             || x == ReturningUpdateExpressionExtensions.Updated2MethodInfo.Name
                             && genericMethod == ReturningUpdateExpressionExtensions.Updated2MethodInfo:
                        List<ProjectionExpression> projections;
                        List<Expression> projectionsClientProjections = [];
                        Dictionary<string, string> aliasMap = [];
                        {
                            var projectionsSource = Visit(methodCallExpression.Arguments[0]);

                            var selector = UnwrapLambdaFromQuote(methodCallExpression.Arguments[2]);

                            var projectionsSelect = TranslateSelect(
                                (ShapedQueryExpression)projectionsSource, selector);

                            var deletedList = new List<List<bool>>();
                            var deletedOnly = false;

                            if (selector.Parameters[0] == selector.Body)
                            {
                            }
                            else if (selector.Parameters.Count > 1 && selector.Parameters[1] == selector.Body)
                            {
                                deletedOnly = true;
                            }
                            else if (selector.Body is NewExpression or MemberInitExpression)
                            {
                                var arguments = selector.Body switch
                                {
                                    NewExpression anonymousType => anonymousType.Arguments,
                                    MemberInitExpression initExpression => initExpression.Bindings
                                        .Cast<MemberAssignment>().Select(z => z.Expression),
                                    _ => throw new ArgumentOutOfRangeException()
                                };

                                foreach (var argument in arguments)
                                {
                                    var list = new List<MemberExpression>();
                                    new MemberExpressionVisitor(list).Visit(argument);
                                    var deleted = list
                                        .Select(m => m.Expression != selector.Parameters[0])
                                        .ToList();

                                    deletedList.Add(deleted);
                                }
                            }
                            else throw new InvalidOperationException();

                            var projectionsSelectQueryExpression = (SelectExpression)projectionsSelect.QueryExpression;

                            projectionsSelectQueryExpression
                                .ApplyProjection(
                                    projectionsSelect.ShaperExpression,
                                    projectionsSelect.ResultCardinality,
                                    ((RelationalQueryCompilationContext)QueryCompilationContext)
                                    .QuerySplittingBehavior.GetValueOrDefault());

                            projections = [.. projectionsSelectQueryExpression.Projection];

                            if (selector.Body is NewExpression newExpression &&
                                newExpression.Arguments.Count > projections.Count)
                            {
                                var projectionsClone = projections.ToArray();

                                var projectionKeyIndexMap = newExpression.Arguments
                                    .GroupBy(z =>
                                        ReplacingExpressionVisitor
                                            .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                    .Select((z, i) => (z, i))
                                    .ToDictionary(z => z.z.Key, z => z.i);

                                projections =
                                [
                                    .. newExpression.Arguments
                                        .Select(v =>
                                            ReplacingExpressionVisitor.Replace(selector.Parameters[^1],
                                                selector.Parameters[0], v).ToString())
                                        .Select(k => projectionKeyIndexMap[k]).Select((index, i) =>
                                            BuildProjectionExpression(projectionsClone[index].Expression,
                                                newExpression.Members![i].Name))
                                ];
                            }

                            if (selector.Body is MemberInitExpression initExpression2)
                            {
                                var arguments = initExpression2.Bindings.Cast<MemberAssignment>()
                                    .Select(z => z.Expression).ToArray();
                                if (arguments.Length > projections.Count)
                                {
                                    var projectionsClone = projections.ToArray();

                                    var projectionKeyIndexMap = arguments
                                        .GroupBy(z =>
                                            ReplacingExpressionVisitor
                                                .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                        .Select((z, i) => (z, i))
                                        .ToDictionary(z => z.z.Key, z => z.i);

                                    projections =
                                    [
                                        .. arguments
                                            .Select(v =>
                                                ReplacingExpressionVisitor.Replace(selector.Parameters[^1],
                                                    selector.Parameters[0], v).ToString())
                                            .Select(k => projectionKeyIndexMap[k]).Select((index, i) =>
                                                BuildProjectionExpression(projectionsClone[index].Expression,
                                                    initExpression2.Bindings[i].Member.Name))
                                    ];
                                }
                            }

                            var clientProjectionField = typeof(SelectExpression).GetField("_clientProjections",
                                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                            var clientProjectionValue =
                                (List<Expression>)clientProjectionField.GetValue(projectionsSelect.QueryExpression)!;
                            projectionsClientProjections.AddRange(clientProjectionValue);

                            for (var i = 0; i < projections.Count; i++)
                            {
                                if (deletedList.Count > 0 && i < deletedList.Count && deletedList[i].Count > 0)
                                {
                                    var flags = deletedList[i];

                                    projections[i] = (ProjectionExpression)
                                        new ListedColumnExpressionVisitor(flags).Visit(projections[i]);
                                }
                                else if (deletedOnly)
                                {
                                    projections[i] = (ProjectionExpression)
                                        new DeletedColumnExpressionVisitor().Visit(projections[i]);
                                }
                            }

                            foreach (var table in projectionsSelectQueryExpression.Tables)
                            {
                                var patternAlias = table switch
                                {
                                    TableExpression t => t.Alias,
                                    JoinExpressionBase t => t.Table.Alias,
                                    _ => throw new InvalidOperationException(nameof(TableExpression.Alias))
                                };

                                aliasMap.Add(patternAlias!, null!);
                            }
                        }

                        var setPropertyCalls = UnwrapLambdaFromQuote(methodCallExpression.Arguments[1]);
                        var nonQuery = TranslateExecuteUpdate(shapedQueryExpression, setPropertyCalls);
                        var update = (UpdateExpression)nonQuery!.Expression;

                        var j = 0;
                        foreach (var table in update.SelectExpression.Tables)
                        {
                            var targetAlias = table switch
                            {
                                TableExpression t => t.Alias,
                                JoinExpressionBase t => t.Table.Alias,
                                _ => throw new InvalidOperationException(nameof(TableExpression.Alias))
                            };

                            var i = aliasMap.Keys.Skip(j++).FirstOrDefault();
                            if (i != null)
                            {
                                aliasMap[i] = targetAlias!;
                            }
                        }

                        for (var i = 0; i < projections.Count; i++)
                        {
                            projections[i] =
                                (ProjectionExpression)new ColumnAliasReplaceExpressionVisitor(aliasMap).Visit(
                                    projections[i]);
                        }

                        var projectionField = typeof(SelectExpression).GetField("_projection",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var projectionFieldValue =
                            (List<ProjectionExpression>)projectionField.GetValue(update.SelectExpression)!;
                        if (projectionFieldValue.Count == 0)
                        {
                            projectionFieldValue.AddRange(projections);
                        }

                        var clientProjectionField2 = typeof(SelectExpression).GetField("_clientProjections",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var clientProjectionFieldValue =
                            (List<Expression>)clientProjectionField2.GetValue(update.SelectExpression)!;
                        if (clientProjectionFieldValue.Count == 0)
                        {
                            clientProjectionFieldValue.AddRange(projectionsClientProjections);
                        }

                        var returningUpdateExpression = new ReturningUpdateExpression(
                            update,
                            projections,
                            shapedQueryExpression.Type);

                        returningUpdateExpression.SaveInto(QueryCompilationContext);

                        var stubSelectSource = Visit(methodCallExpression.Arguments[0]);

                        var stubSelect = TranslateSelect(
                            (ShapedQueryExpression)stubSelectSource,
                            UnwrapLambdaFromQuote(methodCallExpression.Arguments[2]));

                        return stubSelect;
                }
            }
        }

        if (method.DeclaringType == typeof(ReturningDeleteExpressionExtensions))
        {
            var source = Visit(methodCallExpression.Arguments[0]);
            if (source is ShapedQueryExpression shapedQueryExpression)
            {
                var genericMethod = method.IsGenericMethod ? method.GetGenericMethodDefinition() : null;
                switch (method.Name)
                {
                    case var x
                        when x == ReturningDeleteExpressionExtensions.InternalDeletedMethodInfo.Name
                             && genericMethod == ReturningDeleteExpressionExtensions.InternalDeletedMethodInfo
                             || x == ReturningDeleteExpressionExtensions.DeletedMethodInfo.Name
                             && genericMethod == ReturningDeleteExpressionExtensions.DeletedMethodInfo:
                        List<ProjectionExpression> projections;
                        List<Expression> projectionsClientProjections = [];
                        Dictionary<string, string> aliasMap = [];
                        {
                            var projectionsSource = Visit(methodCallExpression.Arguments[0]);

                            var selector = UnwrapLambdaFromQuote(methodCallExpression.Arguments[1]);

                            var projectionsSelect = TranslateSelect(
                                (ShapedQueryExpression)projectionsSource,
                                selector);

                            var projectionsSelectQueryExpression = (SelectExpression)projectionsSelect.QueryExpression;

                            projectionsSelectQueryExpression
                                .ApplyProjection(
                                    projectionsSelect.ShaperExpression,
                                    projectionsSelect.ResultCardinality,
                                    ((RelationalQueryCompilationContext)QueryCompilationContext)
                                    .QuerySplittingBehavior.GetValueOrDefault());

                            projections = [.. projectionsSelectQueryExpression.Projection];

                            if (selector.Body is NewExpression newExpression &&
                                newExpression.Arguments.Count > projections.Count)
                            {
                                var projectionsClone = projections.ToArray();

                                var projectionKeyIndexMap = newExpression.Arguments
                                    .GroupBy(z =>
                                        ReplacingExpressionVisitor
                                            .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                    .Select((z, i) => (z, i))
                                    .ToDictionary(z => z.z.Key, z => z.i);

                                projections =
                                [
                                    .. newExpression.Arguments
                                        .Select(v =>
                                            ReplacingExpressionVisitor.Replace(selector.Parameters[^1],
                                                selector.Parameters[0], v).ToString())
                                        .Select(k => projectionKeyIndexMap[k]).Select((index, i) =>
                                            BuildProjectionExpression(projectionsClone[index].Expression,
                                                newExpression.Members![i].Name))
                                ];
                            }

                            if (selector.Body is MemberInitExpression initExpression2)
                            {
                                var arguments = initExpression2.Bindings.Cast<MemberAssignment>()
                                    .Select(z => z.Expression).ToArray();
                                if (arguments.Length > projections.Count)
                                {
                                    var projectionsClone = projections.ToArray();

                                    var projectionKeyIndexMap = arguments
                                        .GroupBy(z =>
                                            ReplacingExpressionVisitor
                                                .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                        .Select((z, i) => (z, i))
                                        .ToDictionary(z => z.z.Key, z => z.i);

                                    projections =
                                    [
                                        .. arguments
                                            .Select(v =>
                                                ReplacingExpressionVisitor.Replace(selector.Parameters[^1],
                                                    selector.Parameters[0], v).ToString())
                                            .Select(k => projectionKeyIndexMap[k]).Select((index, i) =>
                                                BuildProjectionExpression(projectionsClone[index].Expression,
                                                    initExpression2.Bindings[i].Member.Name))
                                    ];
                                }
                            }

                            var clientProjectionField = typeof(SelectExpression).GetField("_clientProjections",
                                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                            var clientProjectionValue =
                                (List<Expression>)clientProjectionField.GetValue(projectionsSelect.QueryExpression)!;
                            projectionsClientProjections.AddRange(clientProjectionValue);

                            foreach (var table in ((SelectExpression)projectionsSelect.QueryExpression).Tables)
                            {
                                var patternAlias = table switch
                                {
                                    TableExpression t => t.Alias,
                                    JoinExpressionBase t => t.Table.Alias,
                                    _ => throw new InvalidOperationException(nameof(TableExpression.Alias))
                                };

                                aliasMap.Add(patternAlias!, null!);
                            }
                        }

                        var clientProjectionField3 = typeof(SelectExpression).GetField("_clientProjections",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var clientProjectionValue3 =
                            (List<Expression>)clientProjectionField3.GetValue(shapedQueryExpression.QueryExpression)
                            !;
                        if (clientProjectionValue3.Count == 0)
                        {
                            clientProjectionValue3.AddRange(projectionsClientProjections);
                        }

                        var nonQuery = TranslateExecuteDelete(shapedQueryExpression);
                        var delete = (DeleteExpression)nonQuery!.Expression;

                        var j = 0;
                        foreach (var table in delete.SelectExpression.Tables)
                        {
                            var targetAlias = table switch
                            {
                                TableExpression t => t.Alias,
                                JoinExpressionBase t => t.Table.Alias,
                                _ => throw new InvalidOperationException(nameof(TableExpression.Alias))
                            };

                            var i = aliasMap.Keys.Skip(j++).FirstOrDefault();
                            if (i != null)
                            {
                                aliasMap[i] = targetAlias!;
                            }
                        }

                        for (var i = 0; i < projections.Count; i++)
                        {
                            projections[i] =
                                (ProjectionExpression)new ColumnAliasReplaceExpressionVisitor(aliasMap).Visit(
                                    projections[i]);
                        }

                        var projectionField = typeof(SelectExpression).GetField("_projection",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var projectionFieldValue =
                            (List<ProjectionExpression>)projectionField.GetValue(delete.SelectExpression)!;
                        if (projectionFieldValue.Count == 0)
                        {
                            projectionFieldValue.AddRange(projections);
                        }

                        var clientProjectionField2 = typeof(SelectExpression).GetField("_clientProjections",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var clientProjectionFieldValue =
                            (List<Expression>)clientProjectionField2.GetValue(delete.SelectExpression)!;
                        if (clientProjectionFieldValue.Count == 0)
                        {
                            clientProjectionFieldValue.AddRange(projectionsClientProjections);
                        }

                        var returningDeleteExpression = new ReturningDeleteExpression(
                            delete,
                            projections,
                            shapedQueryExpression.Type);

                        returningDeleteExpression.SaveInto(QueryCompilationContext);

                        var stubSelectSource = Visit(methodCallExpression.Arguments[0]);

                        var stubSelect = TranslateSelect(
                            (ShapedQueryExpression)stubSelectSource,
                            UnwrapLambdaFromQuote(methodCallExpression.Arguments[1]));

                        var projectionMappingField = typeof(SelectExpression).GetField("_projectionMapping",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var sourceValue =
                            ((Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(stubSelect
                                .QueryExpression)!)
                            .ToDictionary(y => y.Key, y => y.Value);

                        var targetValue =
                            (Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(
                                returningDeleteExpression.DeleteExpression.SelectExpression)!;
                        if (targetValue.Count == 0)
                        {
                            foreach (var (k, v) in sourceValue)
                            {
                                targetValue.Add(k, v);
                            }
                        }

                        return stubSelect;
                }
            }
        }

        if (method.DeclaringType == typeof(ReturningMergeExpressionExtensions))
        {
            var source = Visit(methodCallExpression.Arguments[0]);
            if (source is ShapedQueryExpression shapedQueryExpression)
            {
                var genericMethod = method.IsGenericMethod ? method.GetGenericMethodDefinition() : null;
                switch (method.Name)
                {
                    case var x
                        when x == ReturningMergeExpressionExtensions.InternalMergedQueryableMethodInfo.Name
                             && genericMethod == ReturningMergeExpressionExtensions
                                 .InternalMergedQueryableMethodInfo
                             || x == ReturningMergeExpressionExtensions.InternalMerged2QueryableMethodInfo.Name
                             && genericMethod == ReturningMergeExpressionExtensions
                                 .InternalMerged2QueryableMethodInfo
                             || x == ReturningMergeExpressionExtensions.MergedQueryableMethodInfo.Name
                             && genericMethod == ReturningMergeExpressionExtensions.MergedQueryableMethodInfo
                             || x == ReturningMergeExpressionExtensions.Merged2QueryableMethodInfo.Name
                             && genericMethod == ReturningMergeExpressionExtensions.Merged2QueryableMethodInfo:
                        List<ProjectionExpression> projections;
                        List<Expression> projectionsClientProjections = [];
                        Dictionary<string, string> aliasMap = [];
                        ValuesExpression? valuesExpression = null;
                        Type valuesExpressionType = null!;
                        Expression? tableValuesExpression = null;
                        Expression matchPredicate = null!;

                        var full = methodCallExpression.Arguments.Count == 11;

                        var whenMatched = methodCallExpression.Arguments[4];
                        var whenMatchedCriteria = full
                            ? methodCallExpression.Arguments[5]
                            : null;
                        var whenNotMatched = full
                            ? methodCallExpression.Arguments[6]
                            : methodCallExpression.Arguments[6 - 1];
                        var whenNotMatchedCriteria = full
                            ? methodCallExpression.Arguments[7]
                            : null;
                        var whenNotMatchedBySource = full
                            ? methodCallExpression.Arguments[8]
                            : methodCallExpression.Arguments[8 - 2];
                        var whenNotBySourceMatchedCriteria = full
                            ? methodCallExpression.Arguments[9]
                            : null;

                        var selectorExpression = full
                            ? methodCallExpression.Arguments[10]
                            : methodCallExpression.Arguments[10 - 3];
                        {
                            {
                                if (methodCallExpression.Arguments[1] is ConstantExpression
                                    {
                                        Value: IEnumerable<object> v
                                    })
                                {
                                    PropertyInfo[]? ps = null;
                                    List<string>? columnNames = null;
                                    var rowValues = new List<RowValueExpression>();

                                    foreach (var entity in v)
                                    {
                                        if (ps is null)
                                        {
                                            valuesExpressionType = entity.GetType();
                                            ps = [.. valuesExpressionType.GetProperties().Where(z => z.CanRead)];
                                            columnNames = [.. ps.Select(p => p.Name)];
                                        }

                                        var rowConstants = new List<SqlExpression>(ps.Length);

                                        foreach (var prop in ps)
                                        {
                                            var rawValue = prop.GetValue(entity);
                                            var mapping = rawValue != null
                                                ? _typeMappingSource.FindMapping(rawValue.GetType())
                                                : RelationalTypeMapping.NullMapping;
                                            var constantExpr =
                                                new SqlConstantExpression(Expression.Constant(rawValue), mapping);
                                            rowConstants.Add(constantExpr);
                                        }

                                        rowValues.Add(new RowValueExpression(rowConstants));
                                    }

                                    if (ps != null && columnNames != null)
                                    {
                                        valuesExpression = new ValuesExpression(
                                            alias: "source",
                                            rowValues: rowValues,
                                            columnNames: columnNames);
                                    }
                                }
                                //else if (methodCallExpression.Arguments[1] is InlineQueryRootExpression inline)
                                //{
                                //    PropertyInfo[]? ps = null;
                                //    List<string>? columnNames = null;
                                //    var rowValues = new List<RowValueExpression>();

                                //    foreach (var value in inline.Values)
                                //    {
                                //        if (value is ConstantExpression { Value: { } entity })
                                //        {
                                //            if (ps is null)
                                //            {
                                //                valuesExpressionType = entity.GetType();
                                //                ps = [.. valuesExpressionType.GetProperties().Where(z => z.CanRead)];
                                //                columnNames = [.. ps.Select(p => p.Name)];
                                //            }

                                //            var rowConstants = new List<SqlExpression>(ps.Length);

                                //            foreach (var prop in ps)
                                //            {
                                //                var rawValue = prop.GetValue(entity);
                                //                var mapping = rawValue != null
                                //                    ? RelationalDependencies.TypeMappingSource.FindMapping(
                                //                        rawValue.GetType())
                                //                    : RelationalTypeMapping.NullMapping;
                                //                var constantExpr =
                                //                    new SqlConstantExpression(rawValue, prop.PropertyType, mapping);
                                //                rowConstants.Add(constantExpr);
                                //            }

                                //            rowValues.Add(new RowValueExpression(rowConstants));
                                //        }
                                //    }

                                //    if (ps != null && columnNames != null)
                                //    {
                                //        valuesExpression = new ValuesExpression(
                                //            alias: "source",
                                //            rowValues: rowValues,
                                //            columnNames: columnNames);
                                //    }
                                //}
                                else
                                {
                                    var shaped = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[1]);
                                    valuesExpressionType = shaped.Type.GetGenericArguments()[0];
                                    tableValuesExpression = (SelectExpression)shaped.QueryExpression;
                                    ((SelectExpression)tableValuesExpression)
                                        .ApplyProjection(
                                            shaped.ShaperExpression,
                                            shaped.ResultCardinality,
                                            ((RelationalQueryCompilationContext)QueryCompilationContext)
                                            .QuerySplittingBehavior.GetValueOrDefault());
                                }
                            }

                            var projectionsSource = Visit(methodCallExpression.Arguments[0]);

                            var selector = UnwrapLambdaFromQuote(selectorExpression);

                            var projectionsSelect = TranslateSelect(
                                (ShapedQueryExpression)projectionsSource, selector);

                            var deletedList = new List<List<bool>>();
                            var deletedOnly = false;

                            if (selector.Parameters[0] == selector.Body)
                            {
                            }
                            else if (selector.Parameters.Count > 1 && selector.Parameters[1] == selector.Body)
                            {
                                deletedOnly = true;
                            }
                            else if (selector.Body is NewExpression or MemberInitExpression)
                            {
                                var arguments = selector.Body switch
                                {
                                    NewExpression anonymousType => anonymousType.Arguments,
                                    MemberInitExpression initExpression => initExpression.Bindings
                                        .Cast<MemberAssignment>()
                                        .Select(z => z.Expression),
                                    _ => throw new ArgumentOutOfRangeException()
                                };

                                foreach (var argument in arguments)
                                {
                                    var list = new List<MemberExpression>();
                                    new MemberExpressionVisitor(list).Visit(argument);
                                    var deleted = list
                                        .Select(m => m.Expression != selector.Parameters[0])
                                        .ToList();

                                    deletedList.Add(deleted);
                                }
                            }
                            else throw new InvalidOperationException();

                            var projectionsSelectQueryExpression = (SelectExpression)projectionsSelect.QueryExpression;

                            projectionsSelectQueryExpression
                                .ApplyProjection(
                                    projectionsSelect.ShaperExpression,
                                    projectionsSelect.ResultCardinality,
                                    ((RelationalQueryCompilationContext)QueryCompilationContext)
                                    .QuerySplittingBehavior.GetValueOrDefault());

                            projections = [.. projectionsSelectQueryExpression.Projection];

                            if (selector.Body is NewExpression newExpression &&
                                newExpression.Arguments.Count > projections.Count)
                            {
                                var projectionsClone = projections.ToArray();

                                var projectionKeyIndexMap = newExpression.Arguments
                                    .GroupBy(z =>
                                        ReplacingExpressionVisitor
                                            .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                    .Select((z, i) => (z, i))
                                    .ToDictionary(z => z.z.Key, z => z.i);

                                projections =
                                [
                                    .. newExpression.Arguments
                                        .Select(v =>
                                            ReplacingExpressionVisitor
                                                .Replace(selector.Parameters[^1], selector.Parameters[0], v).ToString())
                                        .Select(k => projectionKeyIndexMap[k]).Select((index, i) =>
                                            BuildProjectionExpression(projectionsClone[index].Expression,
                                                newExpression.Members![i].Name))
                                ];
                            }

                            if (selector.Body is MemberInitExpression initExpression2)
                            {
                                var arguments = initExpression2.Bindings.Cast<MemberAssignment>()
                                    .Select(z => z.Expression)
                                    .ToArray();
                                if (arguments.Length > projections.Count)
                                {
                                    var projectionsClone = projections.ToArray();

                                    var projectionKeyIndexMap = arguments
                                        .GroupBy(z =>
                                            ReplacingExpressionVisitor
                                                .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                        .Select((z, i) => (z, i))
                                        .ToDictionary(z => z.z.Key, z => z.i);

                                    projections =
                                    [
                                        .. arguments
                                            .Select(v =>
                                                ReplacingExpressionVisitor.Replace(selector.Parameters[^1],
                                                    selector.Parameters[0], v).ToString())
                                            .Select(k => projectionKeyIndexMap[k]).Select((index, i) =>
                                                BuildProjectionExpression(projectionsClone[index].Expression,
                                                    initExpression2.Bindings[i].Member.Name))
                                    ];
                                }
                            }

                            var clientProjectionField = typeof(SelectExpression).GetField("_clientProjections",
                                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                            var clientProjectionValue =
                                (List<Expression>)clientProjectionField.GetValue(projectionsSelect.QueryExpression)!;
                            projectionsClientProjections.AddRange(clientProjectionValue);

                            for (var i = 0; i < projections.Count; i++)
                            {
                                if (deletedList.Count > 0 && i < deletedList.Count && deletedList[i].Count > 0)
                                {
                                    var flags = deletedList[i];

                                    projections[i] = (ProjectionExpression)
                                        new ListedColumnExpressionVisitor(flags).Visit(projections[i]);
                                }
                                else if (deletedOnly)
                                {
                                    projections[i] = (ProjectionExpression)
                                        new DeletedColumnExpressionVisitor().Visit(projections[i]);
                                }
                            }

                            foreach (var table in projectionsSelectQueryExpression.Tables)
                            {
                                var patternAlias = table switch
                                {
                                    TableExpression t => t.Alias,
                                    JoinExpressionBase t => t.Table.Alias,
                                    _ => throw new InvalidOperationException(nameof(TableExpression.Alias))
                                };

                                aliasMap.Add(patternAlias!, null!);
                            }
                        }

                        if (tableValuesExpression != null)
                        {
                            var t = shapedQueryExpression.Type.GetGenericArguments()[0];
                            var p1 = Expression.Parameter(t, "p1");

                            var inner = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[1]);

                            var t2 = inner.Type.GetGenericArguments()[0];
                            var p2 = Expression.Parameter(t2, "p2");

                            var join = TranslateJoin(
                                shapedQueryExpression,
                                inner,
                                UnwrapLambdaFromQuote(methodCallExpression.Arguments[2]),
                                UnwrapLambdaFromQuote(methodCallExpression.Arguments[3]),
                                Expression.Lambda(p1, p1, p2));

                            var joinTable =
                                (InnerJoinExpression)((SelectExpression)join!.QueryExpression).Tables[1];
                            var joinTableAlias = joinTable.Table.Alias!;
                            var predicate = joinTable.JoinPredicate;

                            matchPredicate = AliasReplaceColumnExpressionVisitor.Replace(predicate, joinTableAlias);
                        }
                        else if (valuesExpression != null)
                        {
                            var valuesShapedQuery =
                                BuildValuesShapedQueryExpression(valuesExpression, valuesExpressionType,
                                    _typeMappingSource);

                            var left = RemapLambdaBody(shapedQueryExpression,
                                UnwrapLambdaFromQuote(methodCallExpression.Arguments[2]));
                            var right = RemapLambdaBody(valuesShapedQuery,
                                UnwrapLambdaFromQuote(methodCallExpression.Arguments[3]));

                            SqlExpression predicate = null!;

                            if (left is NewExpression leftNew && right is NewExpression rightNew)
                            {
                                for (var i = 0; i < leftNew.Arguments.Count; i++)
                                {
                                    var leftNewItem = TranslateExpression(leftNew.Arguments[i])!;

                                    var rawRightNewItem =
                                        ProjectionBindingExpressionVisitor.Replace(rightNew.Arguments[i]);

                                    var rightNewItem = TranslateExpression(rawRightNewItem)!;

                                    var part = RelationalDependencies.SqlExpressionFactory.Equal(leftNewItem,
                                        rightNewItem);

                                    predicate = predicate != null!
                                        ? RelationalDependencies.SqlExpressionFactory.AndAlso(predicate, part)
                                        : part;
                                }
                            }
                            else
                            {
                                var leftNewItem = TranslateExpression(left)!;

                                var rawRightNewItem = ProjectionBindingExpressionVisitor.Replace(right);

                                var rightNewItem = TranslateExpression(rawRightNewItem)!;

                                predicate = RelationalDependencies.SqlExpressionFactory.Equal(leftNewItem,
                                    rightNewItem);
                            }

                            matchPredicate = AliasReplaceColumnExpressionVisitor.Replace(predicate, "source");
                        }

                        IReadOnlyList<ColumnValueSetter> whenMatchedColumnValueSetters;
                        {
                            if (whenMatched is not NewArrayExpression newArrayExpression1)
                            {
                                if (whenMatched is ConstantExpression { Value: ITuple[] { Length: 0 } })
                                {
                                    newArrayExpression1 = Expression.NewArrayInit(typeof(ITuple));
                                }
                                else
                                {
                                    var buildNewArrayExpression =
                                        BuildMergeUpdateSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
                                            valuesExpressionType,
                                            shapedQueryExpression.Type.GetGenericArguments()[0]);
                                    var expression = buildNewArrayExpression.Invoke(null, [whenMatched])!;
                                    newArrayExpression1 = (NewArrayExpression)expression;
                                }
                            }

                            var shaped = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[0]);

                            whenMatchedColumnValueSetters = BuildColumnValueSetter(shaped, newArrayExpression1, true);
                        }

                        Expression? whenMatchedPredicate;
                        {
                            if (UnwrapLambdaFromQuote(whenMatchedCriteria) is not { } predicate)
                            {
                                var buildPredicateLambdaExpression =
                                    BuildMergeUpdateSettersPredicateLambdaExpressionMethodInfo.MakeGenericMethod(
                                        valuesExpressionType,
                                        shapedQueryExpression.Type.GetGenericArguments()[0]);
                                var expression = buildPredicateLambdaExpression.Invoke(null, [whenMatched])!;
                                predicate = (LambdaExpression)expression;
                            }

                            var shaped = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[0]);

                            whenMatchedPredicate = BuildPredicateExpression(shaped, predicate, true);
                        }

                        IReadOnlyList<ColumnValueSetter> whenNotMatchedByTargetColumnValueSetters;
                        {
                            if (whenNotMatched is not NewArrayExpression newArrayExpression1)
                            {
                                var buildNewArrayExpression =
                                    BuildMergeInsertSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
                                        valuesExpressionType,
                                        shapedQueryExpression.Type.GetGenericArguments()[0]);
                                var expression = buildNewArrayExpression.Invoke(null, [whenNotMatched])!;
                                newArrayExpression1 = (NewArrayExpression)expression;
                            }

                            var shaped = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[0]);

                            whenNotMatchedByTargetColumnValueSetters =
                                BuildColumnValueSetter(shaped, newArrayExpression1, true);
                        }

                        Expression? whenNotMatchedByTargetPredicate;
                        {
                            var predicate = UnwrapLambdaFromQuote(whenNotMatchedCriteria);

                            ShapedQueryExpression valuesShapedQuery = null!;

                            if (tableValuesExpression != null)
                            {
                                valuesShapedQuery = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[1]);
                            }
                            else if (valuesExpression != null)
                            {
                                valuesShapedQuery = BuildValuesShapedQueryExpression(valuesExpression,
                                    valuesExpressionType, _typeMappingSource);
                            }

                            whenNotMatchedByTargetPredicate =
                                BuildPredicateExpression(valuesShapedQuery, predicate, true);
                        }

                        IReadOnlyList<ColumnValueSetter> whenNotMatchedBySourceColumnValueSetters;
                        {
                            if (whenNotMatchedBySource is not NewArrayExpression newArrayExpression2)
                            {
                                if (whenNotMatchedBySource is ConstantExpression { Value: ITuple[] { Length: 0 } })
                                {
                                    newArrayExpression2 = Expression.NewArrayInit(typeof(ITuple));
                                }
                                else
                                {
                                    var buildNewArrayExpression =
                                        BuildMergeDeleteSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
                                            shapedQueryExpression.Type.GetGenericArguments()[0]);
                                    var expression = buildNewArrayExpression.Invoke(null, [whenNotMatchedBySource])!;
                                    newArrayExpression2 = (NewArrayExpression)expression;
                                }
                            }

                            var shaped = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[0]);

                            whenNotMatchedBySourceColumnValueSetters =
                                BuildColumnValueSetter(shaped, newArrayExpression2, false);
                        }

                        Expression? whenNotMatchedBySourcePredicate;
                        {
                            var predicate = UnwrapLambdaFromQuote(whenNotBySourceMatchedCriteria);

                            var shaped = (ShapedQueryExpression)Visit(methodCallExpression.Arguments[0]);

                            whenNotMatchedBySourcePredicate = BuildPredicateExpression(shaped, predicate, false);
                        }

                        var selectExpression = (SelectExpression)shapedQueryExpression.QueryExpression;
                        var selectExpressionTable = (TableExpression)selectExpression.Tables[0];

                        var j = 0;
                        foreach (var table in selectExpression.Tables)
                        {
                            var targetAlias = table switch
                            {
                                TableExpression t => t.Alias,
                                JoinExpressionBase t => t.Table.Alias,
                                _ => throw new InvalidOperationException(nameof(TableExpression.Alias))
                            };

                            var i = aliasMap.Keys.Skip(j++).FirstOrDefault();
                            if (i != null)
                            {
                                aliasMap[i] = targetAlias!;
                            }
                        }

                        for (var i = 0; i < projections.Count; i++)
                        {
                            projections[i] =
                                (ProjectionExpression)new ColumnAliasReplaceExpressionVisitor(aliasMap).Visit(
                                    projections[i]);
                        }

                        var projectionField = typeof(SelectExpression).GetField("_projection",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var projectionFieldValue =
                            (List<ProjectionExpression>)projectionField.GetValue(selectExpression)!;
                        if (projectionFieldValue.Count == 0)
                        {
                            projectionFieldValue.AddRange(projections);
                        }

                        var clientProjectionField2 = typeof(SelectExpression).GetField("_clientProjections",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var clientProjectionFieldValue =
                            (List<Expression>)clientProjectionField2.GetValue(selectExpression)!;
                        if (clientProjectionFieldValue.Count == 0)
                        {
                            clientProjectionFieldValue.AddRange(projectionsClientProjections);
                        }

                        var returningMergeExpression = new ReturningMergeExpression(
                            selectExpressionTable,
                            selectExpression,
                            valuesExpression: valuesExpression,
                            tableValuesExpression: tableValuesExpression,
                            matchPredicate: matchPredicate,
                            updateColumnValueSetters: whenMatchedColumnValueSetters,
                            updatePredicate: whenMatchedPredicate,
                            insertColumnValueSetters: whenNotMatchedByTargetColumnValueSetters,
                            insertPredicate: whenNotMatchedByTargetPredicate,
                            deleteColumnValueSetters: whenNotMatchedBySourceColumnValueSetters,
                            whenNotMatchedBySourcePredicate,
                            projections: projections,
                            type: shapedQueryExpression.Type);

                        returningMergeExpression.SaveInto(QueryCompilationContext);

                        var stubSelectSource = Visit(methodCallExpression.Arguments[0]);

                        var stubSelect = TranslateSelect(
                            (ShapedQueryExpression)stubSelectSource,
                            UnwrapLambdaFromQuote(selectorExpression));

                        var projectionMappingField = typeof(SelectExpression).GetField("_projectionMapping",
                            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var sourceValue =
                            ((Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(stubSelect
                                .QueryExpression)!)
                            .ToDictionary(y => y.Key, y => y.Value);

                        var targetValue =
                            (Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(
                                returningMergeExpression.SelectExpression)!;
                        if (targetValue.Count == 0)
                        {
                            foreach (var (k, v) in sourceValue)
                            {
                                targetValue.Add(k, v);
                            }
                        }

                        return stubSelect;
                }
            }
        }

        return base.VisitMethodCall(methodCallExpression);
    }

    public static class SettersExtractor
    {
        public static ExecuteUpdateSetter[] ExtractSetters(NewArrayExpression arrayExpression)
        {
            var result = new List<ExecuteUpdateSetter>(arrayExpression.Expressions.Count);

            foreach (var item in arrayExpression.Expressions)
            {
                if (item is not NewExpression tupleNew || tupleNew.Arguments.Count != 2)
                {
                    throw new InvalidOperationException(
                        "Expected a NewExpression representing Tuple<Delegate, object>.");
                }

                // 1. Extract the PropertySelector (unwrap UnaryExpression/Quote if present)
                var propertySelector = UnwrapLambda(tupleNew.Arguments[0]);

                // 2. Extract the ValueExpression and undo the boxing conversion to object
                var valueExpression = UnwrapValue(tupleNew.Arguments[1]);

                result.Add(new ExecuteUpdateSetter(propertySelector, valueExpression));
            }

            return result.ToArray();
        }

        private static LambdaExpression UnwrapLambda(Expression expression)
        {
            while (expression is UnaryExpression { NodeType: ExpressionType.Quote or ExpressionType.Convert } unary)
            {
                expression = unary.Operand;
            }

            return expression as LambdaExpression
                   ?? throw new InvalidOperationException(
                       $"Expected a LambdaExpression, but got {expression.NodeType}.");
        }

        private static Expression UnwrapValue(Expression expression)
        {
            // Unwrap Quote in case ValueExpression is a LambdaExpression
            if (expression is UnaryExpression { NodeType: ExpressionType.Quote } quote)
            {
                return quote.Operand;
            }

            // Undo the `Expression.Convert(valueExpression, typeof(object))` added for value types
            if (expression is UnaryExpression { NodeType: ExpressionType.Convert } convert &&
                convert.Type == typeof(object))
            {
                return convert.Operand;
            }

            return expression;
        }
    }

    public static class SetPropertyCallsBuilder
    {
        public static LambdaExpression Build(Type sourceType, IEnumerable<ExecuteUpdateSetter> setters)
        {
            // 1. Create the root parameter: (SetPropertyCalls<TSource> s) => ...
            var setPropertyCallsType = typeof(SetPropertyCalls<>).MakeGenericType(sourceType);
            var callsParam = Expression.Parameter(setPropertyCallsType, "s");
            Expression currentBody = callsParam;

            // 2. Cache the two generic method definitions on SetPropertyCalls<TSource>
            var methods = typeof(SetPropertyCalls<>)
                .MakeGenericType(sourceType)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == nameof(SetPropertyCalls<>.SetProperty))
                .ToArray();

            // Overload 1: SetProperty<TProperty>(Func<TSource, TProperty>, Func<TSource, TProperty>)
            var funcOverload = methods.Single(m => m.GetParameters()[1].ParameterType.IsGenericType);

            // Overload 2: SetProperty<TProperty>(Func<TSource, TProperty>, TProperty)
            var valueOverload = methods.Single(m => !m.GetParameters()[1].ParameterType.IsGenericType);

            foreach (var setter in setters)
            {
                var propertyType = setter.PropertySelector.ReturnType;
                MethodInfo genericMethod;
                Expression valueArg = setter.ValueExpression;

                // 3. Determine which overload to use based on ValueExpression
                if (valueArg is LambdaExpression valueLambda)
                {
                    // Verify the lambda returns the expected propertyType (convert if needed, e.g., int -> int?)
                    if (valueLambda.ReturnType != propertyType)
                    {
                        var convertedBody = Expression.Convert(valueLambda.Body, propertyType);
                        valueArg = Expression.Lambda(
                            typeof(Func<,>).MakeGenericType(sourceType, propertyType),
                            convertedBody,
                            valueLambda.Parameters);
                    }

                    genericMethod = funcOverload.MakeGenericMethod(propertyType);
                }
                else
                {
                    // Direct value expression (ConstantExpression, MemberExpression, etc.)
                    if (valueArg.Type != propertyType)
                    {
                        valueArg = Expression.Convert(valueArg, propertyType);
                    }

                    genericMethod = valueOverload.MakeGenericMethod(propertyType);
                }

                // 4. Chain the call: currentBody = currentBody.SetProperty(propertySelector, valueArg)
                currentBody = Expression.Call(
                    currentBody,
                    genericMethod,
                    setter.PropertySelector,
                    valueArg);
            }

            // 5. Wrap the chained calls into the final lambda expression
            return Expression.Lambda(currentBody, callsParam);
        }
    }

    private IReadOnlyList<ColumnValueSetter> BuildColumnValueSetter(ShapedQueryExpression shaped,
        NewArrayExpression newArrayExpression, bool firstSource)
    {
        var targetType = shaped.Type.GetGenericArguments()[0];
        var executeUpdateSetters = SettersExtractor.ExtractSetters(newArrayExpression);
        for (var i = 0; i < executeUpdateSetters.Length; i++)
        {
            var x = executeUpdateSetters[i];

            var body = ReplaceMemberExpressionVisitor.Replace(
                (LambdaExpression)x.ValueExpression,
                _typeMappingSource,
                firstSource);

            executeUpdateSetters[i] = x with { ValueExpression = body };
        }

        var setPropertyCalls = SetPropertyCallsBuilder.Build(targetType, executeUpdateSetters);
        if (setPropertyCalls.Body == setPropertyCalls.Parameters[0])
        {
            return [];
        }

        var nonQuery = TranslateExecuteUpdate(shaped, setPropertyCalls)!;
        var update = (UpdateExpression)nonQuery.Expression;
        return update.ColumnValueSetters;
    }

    private Expression? BuildPredicateExpression(ShapedQueryExpression shaped, LambdaExpression? expression,
        bool firstSource)
    {
        Expression? value = null;

        if (expression == null)
        {
        }
        else if (expression.Body is not ConstantExpression { Value: bool constValue })
        {
            var body = ReplaceMemberExpressionVisitor.Replace(expression, _typeMappingSource,
                firstSource);

            var predicateHost = TranslateWhere(
                shaped,
                Expression.Lambda(body, expression.Parameters[^1]))!;
            var predicate = ((SelectExpression)predicateHost.QueryExpression).Predicate!;

            value = predicate;
        }
        else
        {
            var f = RelationalDependencies.SqlExpressionFactory;
            var t = _typeMappingSource;

            value = f.MakeBinary(
                constValue ? ExpressionType.Equal : ExpressionType.NotEqual,
                f.Constant(1, t.GetMappingForValue(1)),
                f.Constant(1, t.GetMappingForValue(1)),
                t.GetMapping(typeof(bool)))!;
        }

        return value;
    }

    private static ShapedQueryExpression BuildValuesShapedQueryExpression(ValuesExpression valuesExpression,
        Type valuesExpressionType, IRelationalTypeMappingSource typeMappingSource)
    {
        var ts = typeof(TableExpression).Assembly.GetTypes().Where(x => x.Name == "TableReferenceExpression")
            .ToList();
        var t = ts[0];
        var tctor = t.GetConstructor([typeof(SelectExpression), typeof(string)]);
        var t2 = typeof(List<>).MakeGenericType(t);
        var t2ctor = t2.GetConstructor([]);

        var ctor = typeof(SelectExpression).GetConstructor(
            BindingFlags.CreateInstance | BindingFlags.NonPublic | BindingFlags.Instance,
            [
                typeof(string),
                    typeof(List<ProjectionExpression>),
                    typeof(List<TableExpressionBase>),
                    t2,
                    typeof(List<SqlExpression>),
                    typeof(List<OrderingExpression>)
            ])!;

        var tableRefs = t2ctor!.Invoke([]);

        var valuesSelect = (SelectExpression)ctor.Invoke([
            "source",
                new List<ProjectionExpression>(),
                new List<TableExpressionBase> { valuesExpression },
                tableRefs,
                new List<SqlExpression>(),
                new List<OrderingExpression>()
        ]);

        var add = t2.GetMethods().FirstOrDefault(x => x.Name == "Add");
        var instance = tctor!.Invoke([valuesSelect, "source"]);
        add!.Invoke(tableRefs, [instance]);

        var constructor = valuesExpressionType.GetConstructors().Single();
        var properties = valuesExpressionType.GetProperties();
        var shaperArguments = new List<Expression>();

        foreach (var prop in properties)
        {
            var column = new CustomColumnExpression(
                prop.Name,
                new CustomColumnExpression.CustomTableExpression("source"),
                Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType,
                typeMappingSource.FindMapping(prop.PropertyType),
                true);

            // Project it out of valuesSelect and read it from ValueBuffer in the shaper
            var projectionIndex = valuesSelect.AddToProjection(column);
            shaperArguments.Add(new ProjectionBindingExpression(valuesSelect, projectionIndex, prop.PropertyType));
        }

        var valuesShaper = Expression.New(constructor, shaperArguments, properties.Cast<MemberInfo>());

        return new ShapedQueryExpression(valuesSelect, valuesShaper);
    }

    protected override ShapedQueryExpression TranslateSelect(ShapedQueryExpression source,
        LambdaExpression selector)
    {
        if (selector.Body == selector.Parameters[0])
        {
            return base.TranslateSelect(source, selector);
        }

        if (selector.Parameters.Count > 1 && selector.Body == selector.Parameters[1])
        {
            var body = ReplacingExpressionVisitor.Replace(selector.Parameters[1], selector.Parameters[0],
                selector.Body);

            return base.TranslateSelect(source, Expression.Lambda(body, selector.Parameters));
        }

        var selectExpression = (SelectExpression)source.QueryExpression;
        if (selectExpression.IsDistinct)
        {
            selectExpression.PushdownIntoSubquery();
        }

        var newSelectorBody = RemapLambdaBody(source, selector);

        var sqlTranslator =
            RelationalDependencies.RelationalSqlTranslatingExpressionVisitorFactory.Create(QueryCompilationContext,
                this);
        var projectionBindingExpressionVisitor =
            new RelationalProjectionBindingExpressionVisitor(this, sqlTranslator);

        return source.UpdateShaperExpression(
            projectionBindingExpressionVisitor.Translate(selectExpression, newSelectorBody));
    }

    private Expression RemapLambdaBody(ShapedQueryExpression shapedQueryExpression,
        LambdaExpression lambdaExpression)
    {
        var lambdaBody = ReplacingExpressionVisitor.Replace(
            lambdaExpression.Parameters.First(), shapedQueryExpression.ShaperExpression, lambdaExpression.Body);

        if (lambdaExpression.Parameters.Count > 1)
        {
            lambdaBody = ReplacingExpressionVisitor.Replace(
                lambdaExpression.Parameters.Skip(1).First(), shapedQueryExpression.ShaperExpression, lambdaBody);
        }

        MethodInfo? expandSharedTypeEntities = null;

        for (var t = GetType().BaseType!; t != typeof(object); t = t.BaseType!)
        {
            expandSharedTypeEntities = t.GetMethod("ExpandSharedTypeEntities",
                BindingFlags.NonPublic | BindingFlags.Instance);

            if (expandSharedTypeEntities is not null)
            {
                break;
            }
        }

        expandSharedTypeEntities = expandSharedTypeEntities ?? throw new InvalidOperationException();

        return (Expression)expandSharedTypeEntities.Invoke(this,
            [(SelectExpression)shapedQueryExpression.QueryExpression, lambdaBody])!;
    }

    private static LambdaExpression UnwrapLambdaFromQuote(Expression? expression)
    {
        return expression switch
        {
            null => null!,
            ConstantExpression { Value: null } => null!,
            UnaryExpression unary when expression.NodeType == ExpressionType.Quote => (LambdaExpression)unary
                .Operand,
            _ => (LambdaExpression)expression
        };
    }

    private static ProjectionExpression BuildProjectionExpression(SqlExpression expression, string name)
    {
        var ctor = typeof(ProjectionExpression).GetConstructor(
            BindingFlags.CreateInstance | BindingFlags.NonPublic | BindingFlags.Instance,
            [typeof(SqlExpression), typeof(string)]);
        var projection = (ProjectionExpression)ctor!.Invoke([expression, name]);
        return projection;
    }

    private class MemberExpressionVisitor(List<MemberExpression> list) : ExpressionVisitor
    {
        protected override Expression VisitMember(MemberExpression node)
        {
            list.Add(node);

            return base.VisitMember(node);
        }
    }

    private class ListedColumnExpressionVisitor(List<bool> list) : ExpressionVisitor
    {
        private readonly List<ColumnExpression> _list = [];

        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression column)
            {
                _list.Add(column);

                if (list[_list.Count - 1])
                {
                    return new DeletedColumnExpression(column.TableAlias, column);
                }

                return column;
            }

            return base.VisitExtension(node);
        }
    }

    private class DeletedColumnExpressionVisitor : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression column)
            {
                return new DeletedColumnExpression(column.TableAlias, column);
            }

            return base.VisitExtension(node);
        }
    }

    private class ColumnAliasReplaceExpressionVisitor(Dictionary<string, string> aliasMap) : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is DeletedColumnExpression deletedColumn)
            {
                if (aliasMap.TryGetValue(deletedColumn.TableAlias, out var alias) &&
                    !string.IsNullOrWhiteSpace(alias))
                {
                    return new DeletedColumnExpression(
                        alias,
                        deletedColumn);
                }
            }
            else if (node is ColumnExpression column)
            {
                if (aliasMap.TryGetValue(column.TableAlias, out var alias) && !string.IsNullOrWhiteSpace(alias))
                {
                    return new CustomTableAliasColumnExpression(
                        alias,
                        column);
                }
            }

            return base.VisitExtension(node);
        }
    }

    private class ReplaceMemberExpressionVisitor : ExpressionVisitor
    {
        private readonly List<Type> _paramTypes = [];
        private readonly IRelationalTypeMappingSource _typeMappingSource;
        private readonly bool _firstSource;

        private ReplaceMemberExpressionVisitor(IRelationalTypeMappingSource typeMappingSource, bool firstSource)
        {
            _typeMappingSource = typeMappingSource;
            _firstSource = firstSource;
        }

        public static Expression Replace(LambdaExpression node, IRelationalTypeMappingSource typeMappingSource,
            bool firstSource)
        {
            var visitor = new ReplaceMemberExpressionVisitor(typeMappingSource, firstSource);

            foreach (var x in node.Parameters)
            {
                visitor._paramTypes.Add(x.Type);
            }

            return visitor.Visit(node.Body);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Expression is ParameterExpression p)
            {
                var column = new CustomColumnExpression(
                    node.Member.Name,
                    p.Name!,
                    node.Type,
                    _typeMappingSource.GetMapping(node.Type),
                    false);

                if (node.Expression.Type == _paramTypes[0] && _firstSource)
                {
                    return new MergeSourceColumnExpression(column);
                }

                return new MergeTargetColumnExpression(column);
            }

            return base.VisitMember(node);
        }
    }

    private class AliasReplaceColumnExpressionVisitor : ExpressionVisitor
    {
        private readonly string _patternAlias;

        private AliasReplaceColumnExpressionVisitor(string patternAlias)
        {
            _patternAlias = patternAlias;
        }

        public static SqlExpression Replace(SqlExpression node, string patternAlias)
        {
            var visitor = new AliasReplaceColumnExpressionVisitor(patternAlias);

            return (SqlExpression)visitor.Visit(node);
        }

        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression c)
            {
                if (c.TableAlias == _patternAlias)
                {
                    return new MergeSourceColumnExpression(c);
                }

                return new MergeTargetColumnExpression(c);
            }

            return base.VisitExtension(node);
        }
    }

    private class ProjectionBindingExpressionVisitor : ExpressionVisitor
    {
        private ProjectionBindingExpressionVisitor()
        {
        }

        public static Expression Replace(Expression node)
        {
            var visitor = new ProjectionBindingExpressionVisitor();

            return visitor.Visit(node);
        }

        protected override Expression VisitExtension(Expression node)
        {
            if (node is ProjectionBindingExpression p)
            {
                var projection = ((SelectExpression)p.QueryExpression).Projection[p.Index!.Value].Expression;

                return projection;
            }

            return base.VisitExtension(node);
        }
    }
}
