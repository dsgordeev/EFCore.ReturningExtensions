using EFCore.ReturningExtensions.Expressions;
using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.SqlServer.Expressions;
using EFCore.ReturningExtensions.SqlServer.Query.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.SqlServer.Infrastructure.Internal;
using Microsoft.EntityFrameworkCore.SqlServer.Query.Internal;
using Microsoft.EntityFrameworkCore.Storage;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using ReturningExtensionsOptionsExtension = EFCore.ReturningExtensions.SqlServer.Extensions.SqlServerDbContextOptionsBuilderExtensions.ReturningExtensionsSqlServerOptionsExtension;

namespace EFCore.ReturningExtensions.SqlServer.Query;

internal class SqlServerReturningQueryableMethodTranslatingExpressionVisitorFactory(
    QueryableMethodTranslatingExpressionVisitorDependencies dependencies,
    RelationalQueryableMethodTranslatingExpressionVisitorDependencies relationalDependencies,
    ISqlServerSingletonOptions sqlServerSingletonOptions)
    : IQueryableMethodTranslatingExpressionVisitorFactory
{
    public QueryableMethodTranslatingExpressionVisitor Create(QueryCompilationContext queryCompilationContext)
    {
        return new SqlServerReturningQueryableMethodTranslatingExpressionVisitor(
            dependencies,
            relationalDependencies,
            (SqlServerQueryCompilationContext)queryCompilationContext,
            sqlServerSingletonOptions);
    }
}

public class SqlServerReturningQueryableMethodTranslatingExpressionVisitor : SqlServerQueryableMethodTranslatingExpressionVisitor
{
    public SqlServerReturningQueryableMethodTranslatingExpressionVisitor(
        QueryableMethodTranslatingExpressionVisitorDependencies dependencies,
        RelationalQueryableMethodTranslatingExpressionVisitorDependencies relationalDependencies,
        SqlServerQueryCompilationContext queryCompilationContext,
        ISqlServerSingletonOptions sqlServerSingletonOptions) :
        base(dependencies,
            relationalDependencies,
            queryCompilationContext,
            sqlServerSingletonOptions)
    {
    }

    protected SqlServerReturningQueryableMethodTranslatingExpressionVisitor(SqlServerQueryableMethodTranslatingExpressionVisitor parentVisitor) : base(parentVisitor)
    {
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
                                    MemberInitExpression initExpression => initExpression.Bindings.Cast<MemberAssignment>().Select(z => z.Expression),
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

                            if (selector.Body is NewExpression newExpression && newExpression.Arguments.Count > projections.Count)
                            {
                                var projectionsClone = projections.ToArray();

                                var projectionKeyIndexMap = newExpression.Arguments
                                    .GroupBy(z => ReplacingExpressionVisitor.Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                    .Select((z, i) => (z, i))
                                    .ToDictionary(z => z.z.Key, z => z.i);

                                projections = [.. newExpression.Arguments.Select(v => ReplacingExpressionVisitor.Replace(selector.Parameters[^1], selector.Parameters[0], v).ToString()).Select(k => projectionKeyIndexMap[k]).Select((index, i) => new ProjectionExpression(projectionsClone[index].Expression, newExpression.Members![i].Name))];
                            }
                            if (selector.Body is MemberInitExpression initExpression2)
                            {
                                var arguments = initExpression2.Bindings.Cast<MemberAssignment>().Select(z => z.Expression).ToArray();
                                if (arguments.Length > projections.Count)
                                {
                                    var projectionsClone = projections.ToArray();

                                    var projectionKeyIndexMap = arguments
                                        .GroupBy(z =>
                                            ReplacingExpressionVisitor
                                                .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                        .Select((z, i) => (z, i))
                                        .ToDictionary(z => z.z.Key, z => z.i);

                                    projections = [.. arguments.Select(v => ReplacingExpressionVisitor.Replace(selector.Parameters[^1], selector.Parameters[0], v).ToString()).Select(k => projectionKeyIndexMap[k]).Select((index, i) => new ProjectionExpression(projectionsClone[index].Expression, initExpression2.Bindings[i].Member.Name))];
                                }
                            }

                            var clientProjectionField = typeof(SelectExpression).GetField("_clientProjections", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                            var clientProjectionValue = (List<Expression>)clientProjectionField.GetValue(projectionsSelect.QueryExpression)!;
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

                        if (methodCallExpression.Arguments[1] is not NewArrayExpression newArrayExpression)
                        {
                            var buildNewArrayExpression = UpdateMethods.BuildUpdateSettersNewArrayExpressionMethodInfo.MakeGenericMethod(shapedQueryExpression.Type.GetGenericArguments()[0]);
                            var expression = buildNewArrayExpression.Invoke(null, [methodCallExpression.Arguments[1]])!;
                            newArrayExpression = (NewArrayExpression)expression;
                        }
                        var array = new ExecuteUpdateSetter[newArrayExpression.Expressions.Count];
                        for (var i = 0; i < array.Length; i++)
                        {
                            var obj = (NewExpression)newArrayExpression.Expressions[i];
                            var propertySelector = (LambdaExpression)obj.Arguments[0];
                            var expression = obj.Arguments[1];
                            if (expression is UnaryExpression { NodeType: ExpressionType.Convert } unaryExpression)
                            {
                                var operand = unaryExpression.Operand;
                                if (expression.Type == typeof(object))
                                {
                                    expression = operand;
                                }
                            }
                            array[i] = new ExecuteUpdateSetter(propertySelector, expression);
                        }

                        var update = TranslateExecuteUpdate(shapedQueryExpression, array)!;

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
                            projections[i] = (ProjectionExpression)new ColumnAliasReplaceExpressionVisitor(aliasMap).Visit(projections[i]);
                        }

                        var projectionField = typeof(SelectExpression).GetField("_projection", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var projectionFieldValue = (List<ProjectionExpression>)projectionField.GetValue(update.SelectExpression)!;
                        if (projectionFieldValue.Count == 0)
                        {
                            projectionFieldValue.AddRange(projections);
                        }

                        var clientProjectionField2 = typeof(SelectExpression).GetField("_clientProjections", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var clientProjectionFieldValue = (List<Expression>)clientProjectionField2.GetValue(update.SelectExpression)!;
                        if (clientProjectionFieldValue.Count == 0)
                        {
                            clientProjectionFieldValue.AddRange(projectionsClientProjections);
                        }

                        var returningUpdateExpression = new ReturningUpdateExpression(
                            update,
                            projections,
                            shapedQueryExpression.Type);

                        var stubSelectSource = Visit(methodCallExpression.Arguments[0]);

                        var stubSelect = TranslateSelect(
                            (ShapedQueryExpression)stubSelectSource,
                            UnwrapLambdaFromQuote(methodCallExpression.Arguments[2]));

                        var projectionMappingField = typeof(SelectExpression).GetField("_projectionMapping", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var sourceValue = ((Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(stubSelect.QueryExpression)!)
                            .ToDictionary(y => y.Key, y => y.Value);

                        var targetValue = (Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(returningUpdateExpression.UpdateExpression.SelectExpression)!;
                        if (targetValue.Count == 0)
                        {
                            foreach (var (k, v) in sourceValue)
                            {
                                targetValue.Add(k, v);
                            }
                        }

                        var info = QueryCompilationContext.ContextOptions
                            .FindExtension<ReturningExtensionsOptionsExtension>()!;

                        if (info.UseInject)
                        {
                            var enrichedSelectExpression = ((SelectExpression)stubSelect.QueryExpression)
                                .AppendExpressionAnnotation(returningUpdateExpression);

                            return stubSelect.UpdateQueryExpression(enrichedSelectExpression);
                        }

                        return stubSelect.UpdateQueryExpression(returningUpdateExpression);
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

                            if (selector.Body is NewExpression newExpression && newExpression.Arguments.Count > projections.Count)
                            {
                                var projectionsClone = projections.ToArray();

                                var projectionKeyIndexMap = newExpression.Arguments
                                    .GroupBy(z => ReplacingExpressionVisitor.Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                    .Select((z, i) => (z, i))
                                    .ToDictionary(z => z.z.Key, z => z.i);

                                projections = [.. newExpression.Arguments.Select(v => ReplacingExpressionVisitor.Replace(selector.Parameters[^1], selector.Parameters[0], v).ToString()).Select(k => projectionKeyIndexMap[k]).Select((index, i) => new ProjectionExpression(projectionsClone[index].Expression, newExpression.Members![i].Name))];
                            }
                            if (selector.Body is MemberInitExpression initExpression2)
                            {
                                var arguments = initExpression2.Bindings.Cast<MemberAssignment>().Select(z => z.Expression).ToArray();
                                if (arguments.Length > projections.Count)
                                {
                                    var projectionsClone = projections.ToArray();

                                    var projectionKeyIndexMap = arguments
                                        .GroupBy(z =>
                                            ReplacingExpressionVisitor
                                                .Replace(selector.Parameters[^1], selector.Parameters[0], z).ToString())
                                        .Select((z, i) => (z, i))
                                        .ToDictionary(z => z.z.Key, z => z.i);

                                    projections = [.. arguments.Select(v => ReplacingExpressionVisitor.Replace(selector.Parameters[^1], selector.Parameters[0], v).ToString()).Select(k => projectionKeyIndexMap[k]).Select((index, i) => new ProjectionExpression(projectionsClone[index].Expression, initExpression2.Bindings[i].Member.Name))];
                                }
                            }


                            var clientProjectionField = typeof(SelectExpression).GetField("_clientProjections", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                            var clientProjectionValue = (List<Expression>)clientProjectionField.GetValue(projectionsSelect.QueryExpression)!;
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

                        var delete = TranslateExecuteDelete(shapedQueryExpression)!;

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
                            projections[i] = (ProjectionExpression)new ColumnAliasReplaceExpressionVisitor(aliasMap).Visit(projections[i]);
                        }

                        var projectionField = typeof(SelectExpression).GetField("_projection", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var projectionFieldValue = (List<ProjectionExpression>)projectionField.GetValue(delete.SelectExpression)!;
                        if (projectionFieldValue.Count == 0)
                        {
                            projectionFieldValue.AddRange(projections);
                        }

                        var clientProjectionField2 = typeof(SelectExpression).GetField("_clientProjections", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var clientProjectionFieldValue = (List<Expression>)clientProjectionField2.GetValue(delete.SelectExpression)!;
                        if (clientProjectionFieldValue.Count == 0)
                        {
                            clientProjectionFieldValue.AddRange(projectionsClientProjections);
                        }

                        var returningDeleteExpression = new ReturningDeleteExpression(
                            delete,
                            projections,
                            shapedQueryExpression.Type);

                        var stubSelectSource = Visit(methodCallExpression.Arguments[0]);

                        var stubSelect = TranslateSelect(
                            (ShapedQueryExpression)stubSelectSource,
                            UnwrapLambdaFromQuote(methodCallExpression.Arguments[1]));

                        var projectionMappingField = typeof(SelectExpression).GetField("_projectionMapping", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                        var sourceValue = ((Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(stubSelect.QueryExpression)!)
                            .ToDictionary(y => y.Key, y => y.Value);

                        var targetValue = (Dictionary<ProjectionMember, Expression>)projectionMappingField.GetValue(returningDeleteExpression.DeleteExpression.SelectExpression)!;
                        if (targetValue.Count == 0)
                        {
                            foreach (var (k, v) in sourceValue)
                            {
                                targetValue.Add(k, v);
                            }
                        }

                        var info = QueryCompilationContext.ContextOptions
                            .FindExtension<ReturningExtensionsOptionsExtension>()!;

                        if (info.UseInject)
                        {
                            var enrichedSelectExpression = ((SelectExpression)stubSelect.QueryExpression)
                                .AppendExpressionAnnotation(returningDeleteExpression);

                            return stubSelect.UpdateQueryExpression(enrichedSelectExpression);
                        }

                        return stubSelect.UpdateQueryExpression(returningDeleteExpression);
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
                             && genericMethod == ReturningMergeExpressionExtensions.InternalMergedQueryableMethodInfo
                             || x == ReturningMergeExpressionExtensions.InternalMerged2QueryableMethodInfo.Name
                             && genericMethod == ReturningMergeExpressionExtensions.InternalMerged2QueryableMethodInfo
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
                                                ? RelationalDependencies.TypeMappingSource.FindMapping(rawValue.GetType())
                                                : RelationalTypeMapping.NullMapping;
                                            var constantExpr =
                                                new SqlConstantExpression(rawValue, prop.PropertyType, mapping);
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
                                else if (methodCallExpression.Arguments[1] is InlineQueryRootExpression inline)
                                {
                                    PropertyInfo[]? ps = null;
                                    List<string>? columnNames = null;
                                    var rowValues = new List<RowValueExpression>();

                                    foreach (var value in inline.Values)
                                    {
                                        if (value is ConstantExpression { Value: { } entity })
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
                                                    ? RelationalDependencies.TypeMappingSource.FindMapping(
                                                        rawValue.GetType())
                                                    : RelationalTypeMapping.NullMapping;
                                                var constantExpr =
                                                    new SqlConstantExpression(rawValue, prop.PropertyType, mapping);
                                                rowConstants.Add(constantExpr);
                                            }

                                            rowValues.Add(new RowValueExpression(rowConstants));
                                        }
                                    }

                                    if (ps != null && columnNames != null)
                                    {
                                        valuesExpression = new ValuesExpression(
                                            alias: "source",
                                            rowValues: rowValues,
                                            columnNames: columnNames);
                                    }
                                }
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
                                    MemberInitExpression initExpression => initExpression.Bindings.Cast<MemberAssignment>()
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
                                        new ProjectionExpression(projectionsClone[index].Expression,
                                            newExpression.Members![i].Name))
                                ];
                            }

                            if (selector.Body is MemberInitExpression initExpression2)
                            {
                                var arguments = initExpression2.Bindings.Cast<MemberAssignment>().Select(z => z.Expression)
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
                                            new ProjectionExpression(projectionsClone[index].Expression,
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

                            var joinTable = (InnerJoinExpression)((SelectExpression)join!.QueryExpression).Tables[1];
                            var joinTableAlias = joinTable.Table.Alias!;
                            var predicate = joinTable.JoinPredicate;

                            matchPredicate = AliasReplaceColumnExpressionVisitor.Replace(predicate, joinTableAlias);
                        }
                        else if (valuesExpression != null)
                        {
                            var valuesShapedQuery =
                                BuildValuesShapedQueryExpression(valuesExpression, valuesExpressionType);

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
                                        MergeMethods.BuildMergeUpdateSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
                                            valuesExpressionType,
                                            shapedQueryExpression.Type.GetGenericArguments()[0]);
                                    var expression = buildNewArrayExpression.Invoke(null, [whenMatched])!;
                                    newArrayExpression1 = (NewArrayExpression)expression;
                                }
                            }

                            var shaped = shapedQueryExpression;

                            whenMatchedColumnValueSetters = BuildColumnValueSetter(shaped, newArrayExpression1, true);
                        }

                        Expression? whenMatchedPredicate;
                        {
                            if (UnwrapLambdaFromQuote(whenMatchedCriteria) is not { } predicate)
                            {
                                var buildPredicateLambdaExpression =
                                    MergeMethods.BuildMergeUpdateSettersPredicateLambdaExpressionMethodInfo.MakeGenericMethod(
                                        valuesExpressionType,
                                        shapedQueryExpression.Type.GetGenericArguments()[0]);
                                var expression = buildPredicateLambdaExpression.Invoke(null, [whenMatched])!;
                                predicate = (LambdaExpression)expression;
                            }

                            var shaped = shapedQueryExpression;

                            whenMatchedPredicate = BuildPredicateExpression(shaped, predicate, true);
                        }

                        IReadOnlyList<ColumnValueSetter> whenNotMatchedByTargetColumnValueSetters;
                        {
                            if (whenNotMatched is not NewArrayExpression newArrayExpression1)
                            {
                                var buildNewArrayExpression =
                                    MergeMethods.BuildMergeInsertSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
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
                                valuesShapedQuery =
                                    BuildValuesShapedQueryExpression(valuesExpression, valuesExpressionType);
                            }

                            whenNotMatchedByTargetPredicate = BuildPredicateExpression(valuesShapedQuery, predicate, true);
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
                                        MergeMethods.BuildMergeDeleteSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
                                            shapedQueryExpression.Type.GetGenericArguments()[0]);
                                    var expression = buildNewArrayExpression.Invoke(null, [whenNotMatchedBySource])!;
                                    newArrayExpression2 = (NewArrayExpression)expression;
                                }
                            }

                            var shaped = shapedQueryExpression;

                            whenNotMatchedBySourceColumnValueSetters = BuildColumnValueSetter(shaped, newArrayExpression2, false);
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

                        var info = QueryCompilationContext.ContextOptions
                            .FindExtension<ReturningExtensionsOptionsExtension>()!;

                        if (info.UseInject)
                        {
                            var enrichedSelectExpression = ((SelectExpression)stubSelect.QueryExpression)
                                .AppendExpressionAnnotation(returningMergeExpression);

                            return stubSelect.UpdateQueryExpression(enrichedSelectExpression);
                        }

                        return stubSelect.UpdateQueryExpression(returningMergeExpression);
                }
            }
        }
        if (method.DeclaringType == typeof(ReturningUpsertExpressionExtensions))
        {
            var source = Visit(methodCallExpression.Arguments[0]);
            if (source is ShapedQueryExpression shapedQueryExpression)
            {
                var genericMethod = method.IsGenericMethod ? method.GetGenericMethodDefinition() : null;
                switch (method.Name)
                {
                    case var x
                        when x == ReturningUpsertExpressionExtensions.InternalUpsertedQueryableMethodInfo.Name
                             && genericMethod == ReturningUpsertExpressionExtensions.InternalUpsertedQueryableMethodInfo
                             || x == ReturningUpsertExpressionExtensions.InternalUpserted2QueryableMethodInfo.Name
                             && genericMethod == ReturningUpsertExpressionExtensions.InternalUpserted2QueryableMethodInfo
                             || x == ReturningUpsertExpressionExtensions.UpsertedQueryableMethodInfo.Name
                             && genericMethod == ReturningUpsertExpressionExtensions.UpsertedQueryableMethodInfo
                             || x == ReturningUpsertExpressionExtensions.Upserted2QueryableMethodInfo.Name
                             && genericMethod == ReturningUpsertExpressionExtensions.Upserted2QueryableMethodInfo:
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
                                                ? RelationalDependencies.TypeMappingSource.FindMapping(rawValue.GetType())
                                                : RelationalTypeMapping.NullMapping;
                                            var constantExpr =
                                                new SqlConstantExpression(rawValue, prop.PropertyType, mapping);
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
                                else if (methodCallExpression.Arguments[1] is InlineQueryRootExpression inline)
                                {
                                    PropertyInfo[]? ps = null;
                                    List<string>? columnNames = null;
                                    var rowValues = new List<RowValueExpression>();

                                    foreach (var value in inline.Values)
                                    {
                                        if (value is ConstantExpression { Value: { } entity })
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
                                                    ? RelationalDependencies.TypeMappingSource.FindMapping(
                                                        rawValue.GetType())
                                                    : RelationalTypeMapping.NullMapping;
                                                var constantExpr =
                                                    new SqlConstantExpression(rawValue, prop.PropertyType, mapping);
                                                rowConstants.Add(constantExpr);
                                            }

                                            rowValues.Add(new RowValueExpression(rowConstants));
                                        }
                                    }

                                    if (ps != null && columnNames != null)
                                    {
                                        valuesExpression = new ValuesExpression(
                                            alias: "source",
                                            rowValues: rowValues,
                                            columnNames: columnNames);
                                    }
                                }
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
                                    MemberInitExpression initExpression => initExpression.Bindings.Cast<MemberAssignment>()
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
                                        new ProjectionExpression(projectionsClone[index].Expression,
                                            newExpression.Members![i].Name))
                                ];
                            }

                            if (selector.Body is MemberInitExpression initExpression2)
                            {
                                var arguments = initExpression2.Bindings.Cast<MemberAssignment>().Select(z => z.Expression)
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
                                            new ProjectionExpression(projectionsClone[index].Expression,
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

                            var joinTable = (InnerJoinExpression)((SelectExpression)join!.QueryExpression).Tables[1];
                            var joinTableAlias = joinTable.Table.Alias!;
                            var predicate = joinTable.JoinPredicate;

                            matchPredicate = AliasReplaceColumnExpressionVisitor.Replace(predicate, joinTableAlias);
                        }
                        else if (valuesExpression != null)
                        {
                            var valuesShapedQuery =
                                BuildValuesShapedQueryExpression(valuesExpression, valuesExpressionType);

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
                                        UpsertMethods.BuildUpsertUpdateSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
                                            valuesExpressionType,
                                            shapedQueryExpression.Type.GetGenericArguments()[0]);
                                    var expression = buildNewArrayExpression.Invoke(null, [whenMatched])!;
                                    newArrayExpression1 = (NewArrayExpression)expression;
                                }
                            }

                            var shaped = shapedQueryExpression;

                            whenMatchedColumnValueSetters = BuildColumnValueSetter(shaped, newArrayExpression1, true);
                        }

                        Expression? whenMatchedPredicate;
                        {
                            if (UnwrapLambdaFromQuote(whenMatchedCriteria) is not { } predicate)
                            {
                                var buildPredicateLambdaExpression =
                                    UpsertMethods.BuildUpsertUpdateSettersPredicateLambdaExpressionMethodInfo.MakeGenericMethod(
                                        valuesExpressionType,
                                        shapedQueryExpression.Type.GetGenericArguments()[0]);
                                var expression = buildPredicateLambdaExpression.Invoke(null, [whenMatched])!;
                                predicate = (LambdaExpression)expression;
                            }

                            var shaped = shapedQueryExpression;

                            whenMatchedPredicate = BuildPredicateExpression(shaped, predicate, true);
                        }

                        IReadOnlyList<ColumnValueSetter> whenNotMatchedByTargetColumnValueSetters;
                        {
                            if (whenNotMatched is not NewArrayExpression newArrayExpression1)
                            {
                                var buildNewArrayExpression =
                                    UpsertMethods.BuildUpsertInsertSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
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
                                valuesShapedQuery =
                                    BuildValuesShapedQueryExpression(valuesExpression, valuesExpressionType);
                            }

                            whenNotMatchedByTargetPredicate = BuildPredicateExpression(valuesShapedQuery, predicate, true);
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
                                        UpsertMethods.BuildUpsertDeleteSettersNewArrayExpressionMethodInfo.MakeGenericMethod(
                                            shapedQueryExpression.Type.GetGenericArguments()[0]);
                                    var expression = buildNewArrayExpression.Invoke(null, [whenNotMatchedBySource])!;
                                    newArrayExpression2 = (NewArrayExpression)expression;
                                }
                            }

                            var shaped = shapedQueryExpression;

                            whenNotMatchedBySourceColumnValueSetters = BuildColumnValueSetter(shaped, newArrayExpression2, false);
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

                        var returningUpsertExpression = new ReturningUpsertExpression(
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
                                returningUpsertExpression.SelectExpression)!;
                        if (targetValue.Count == 0)
                        {
                            foreach (var (k, v) in sourceValue)
                            {
                                targetValue.Add(k, v);
                            }
                        }

                        var info = QueryCompilationContext.ContextOptions
                            .FindExtension<ReturningExtensionsOptionsExtension>()!;

                        if (info.UseInject)
                        {
                            var enrichedSelectExpression = ((SelectExpression)stubSelect.QueryExpression)
                                .AppendExpressionAnnotation(returningUpsertExpression);

                            return stubSelect.UpdateQueryExpression(enrichedSelectExpression);
                        }

                        return stubSelect.UpdateQueryExpression(returningUpsertExpression);
                }
            }
        }


        return base.VisitMethodCall(methodCallExpression);
    }

    private IReadOnlyList<ColumnValueSetter> BuildColumnValueSetter(ShapedQueryExpression shaped,
        NewArrayExpression newArrayExpression, bool firstSource)
    {
        var result = new List<ColumnValueSetter>(newArrayExpression.Expressions.Count);
        foreach (var t in newArrayExpression.Expressions)
        {
            var obj = (NewExpression)t;
            var propertySelector = (LambdaExpression)obj.Arguments[0];
            var expression = (LambdaExpression)obj.Arguments[1];

            TryTranslateSetters(
                shaped,
                [new ExecuteUpdateSetter(propertySelector, propertySelector)],
                out var columnSetters,
                out _);

            var setter = columnSetters![0];
            var column = setter.Column;

            var body = ReplaceMemberExpressionVisitor.Replace(
                expression,
                QueryCompilationContext.Model,
                RelationalDependencies.TypeMappingSource,
                firstSource);

            TryTranslateSetters(
                shaped,
                [
                    new ExecuteUpdateSetter(
                        propertySelector,
                        Expression.Lambda(body, propertySelector.Parameters))
                ],
                out columnSetters,
                out _);

            var value = columnSetters![0].Value;

            result.Add(new ColumnValueSetter(column, value));
        }

        return result.AsReadOnly();
    }

    private static ShapedQueryExpression BuildValuesShapedQueryExpression(ValuesExpression valuesExpression,
        Type valuesExpressionType)
    {
        var valuesSelect = new SelectExpression(
            alias: "source",
            tables: [valuesExpression],
            predicate: null,
            groupBy: [],
            having: null,
            projections: [],
            distinct: false,
            orderings: [],
            offset: null,
            limit: null,
            tags: new HashSet<string>(),
            annotations: new Dictionary<string, IAnnotation>(),
            sqlAliasManager: new SqlAliasManager(),
            isMutable: true);

        Expression valuesShaper;

        var hasCompilerGeneratedAttribute =
            valuesExpressionType.GetCustomAttributes(typeof(CompilerGeneratedAttribute), false).Length > 0;
        var nameContainsAnonymousType = valuesExpressionType.FullName!.Contains("AnonymousType");
        var isAnonymousType = hasCompilerGeneratedAttribute && nameContainsAnonymousType;

        if (isAnonymousType)
        {
            var constructor = valuesExpressionType.GetConstructors().Single();
            var properties = valuesExpressionType.GetProperties();
            var shaperArguments = new List<Expression>();

            foreach (var prop in properties)
            {
                var column = valuesSelect.CreateColumnExpression(
                    valuesExpression,
                    prop.Name,
                    prop.PropertyType,
                    typeMapping: null,
                    columnNullable: true);

                var projectionIndex = valuesSelect.AddToProjection(column);
                shaperArguments.Add(new ProjectionBindingExpression(valuesSelect, projectionIndex, prop.PropertyType));
            }

            valuesShaper = Expression.New(constructor, shaperArguments, properties.Cast<MemberInfo>());
        }
        else if (valuesExpressionType.GetConstructor(
                     BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes) is
                 { } emptyCtor)
        {
            var properties = valuesExpressionType.GetProperties();
            var newExpr = Expression.New(emptyCtor);

            var bindings = new List<MemberBinding>();

            foreach (var prop in properties)
            {
                var column = valuesSelect.CreateColumnExpression(
                    valuesExpression,
                    prop.Name,
                    prop.PropertyType,
                    typeMapping: null,
                    columnNullable: true);

                var projectionIndex = valuesSelect.AddToProjection(column);
                var valueExpr = new ProjectionBindingExpression(
                    valuesSelect, projectionIndex, prop.PropertyType);

                bindings.Add(Expression.Bind(prop, valueExpr));
            }

            valuesShaper = Expression.MemberInit(newExpr, bindings);
        }
        else
        {
            throw new NotImplementedException("Not Implemented Yet");
        }

        return new ShapedQueryExpression(valuesSelect, valuesShaper);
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
            var body = ReplaceMemberExpressionVisitor.Replace(
                expression,
                QueryCompilationContext.Model,
                RelationalDependencies.TypeMappingSource,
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
            var t = RelationalDependencies.TypeMappingSource;

            value = f.MakeBinary(
                constValue ? ExpressionType.Equal : ExpressionType.NotEqual,
                f.Constant(1, t.GetMappingForValue(1)),
                f.Constant(1, t.GetMappingForValue(1)),
                t.GetMapping(typeof(bool)))!;
        }

        return value;
    }



    protected override ShapedQueryExpression TranslateSelect(ShapedQueryExpression source, LambdaExpression selector)
    {
        if (selector.Body == selector.Parameters[0])
        {
            return base.TranslateSelect(source, selector);
        }

        if (selector.Parameters.Count > 1 && selector.Body == selector.Parameters[1])
        {
            var body = ReplacingExpressionVisitor.Replace(selector.Parameters[1], selector.Parameters[0], selector.Body);

            return base.TranslateSelect(source, Expression.Lambda(body, selector.Parameters));
        }

        var selectExpression = (SelectExpression)source.QueryExpression;
        if (selectExpression.IsDistinct)
        {
            selectExpression.PushdownIntoSubquery();
        }

        var newSelectorBody = RemapLambdaBody(source, selector);

        var sqlTranslator = RelationalDependencies.RelationalSqlTranslatingExpressionVisitorFactory.Create(QueryCompilationContext, this);
        var projectionBindingExpressionVisitor = new RelationalProjectionBindingExpressionVisitor(this, sqlTranslator);

        return source.UpdateShaperExpression(projectionBindingExpressionVisitor.Translate(selectExpression, newSelectorBody));
    }

    private Expression RemapLambdaBody(ShapedQueryExpression shapedQueryExpression, LambdaExpression lambdaExpression)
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

        return (Expression)expandSharedTypeEntities.Invoke(this, [(SelectExpression)shapedQueryExpression.QueryExpression, lambdaBody])!;
    }

    private static LambdaExpression UnwrapLambdaFromQuote(Expression? expression)
    {
        return expression switch
        {
            null => null!,
            ConstantExpression { Value: null } => null!,
            UnaryExpression unary when expression.NodeType == ExpressionType.Quote => (LambdaExpression)unary.Operand,
            _ => (LambdaExpression)expression
        };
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
                    return new DeletedColumnExpression(
                        column.Name,
                        column.TableAlias,
                        column.Type,
                        column.TypeMapping,
                        column.IsNullable);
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
                return new DeletedColumnExpression(
                    column.Name,
                    column.TableAlias,
                    column.Type,
                    column.TypeMapping,
                    column.IsNullable);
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
                if (aliasMap.TryGetValue(deletedColumn.TableAlias, out var alias) && !string.IsNullOrWhiteSpace(alias))
                {
                    return new DeletedColumnExpression(
                        deletedColumn.Name,
                        alias,
                        deletedColumn.Type,
                        deletedColumn.TypeMapping,
                        deletedColumn.IsNullable);
                }
            }
            else if (node is ColumnExpression column)
            {
                if (aliasMap.TryGetValue(column.TableAlias, out var alias) && !string.IsNullOrWhiteSpace(alias))
                {
                    return new ColumnExpression(
                        column.Name,
                        alias,
                        column.Column,
                        column.Type,
                        column.TypeMapping,
                        column.IsNullable);
                }
            }

            return base.VisitExtension(node);
        }
    }

    private class ReplaceMemberExpressionVisitor : ExpressionVisitor
    {
        private readonly List<ParameterExpression> _params = [];
        private readonly IModel _model;
        private readonly IRelationalTypeMappingSource _typeMappingSource;
        private readonly bool _firstSource;

        private ReplaceMemberExpressionVisitor(IModel model, IRelationalTypeMappingSource typeMappingSource, bool firstSource)
        {
            _model = model;
            _typeMappingSource = typeMappingSource;
            _firstSource = firstSource;
        }

        public static Expression Replace(LambdaExpression node, IModel model, IRelationalTypeMappingSource typeMappingSource,
            bool firstSource)
        {
            var visitor = new ReplaceMemberExpressionVisitor(model, typeMappingSource, firstSource);

            foreach (var x in node.Parameters)
            {
                visitor._params.Add(x);
            }

            return visitor.Visit(node.Body);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Expression is ParameterExpression p)
            {
                var column = new ColumnExpression(
                    GetColumnName(_model, p.Type, node.Member.Name),
                    p.Name!,
                    node.Type,
                    _typeMappingSource.GetMapping(node.Type),
                    false);

                if (node.Expression == _params[0] && _firstSource)
                {
                    return new MergeSourceColumnExpression(column);
                }

                return new MergeTargetColumnExpression(column);
            }

            return base.VisitMember(node);
        }

        private static string GetColumnName(IModel model, Type clrEntityType, string propertyName)
        {
            var entityType = model.FindEntityType(clrEntityType);
            if (entityType == null)
                return propertyName;

            var property = entityType.FindProperty(propertyName);
            if (property == null)
                return propertyName;

            var tableName = entityType.GetTableName();
            if (tableName == null)
                return propertyName;

            var storeObject = StoreObjectIdentifier.Table(tableName, entityType.GetSchema());
            return property.GetColumnName(storeObject)!;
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