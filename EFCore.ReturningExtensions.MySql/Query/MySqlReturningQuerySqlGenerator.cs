using EFCore.ReturningExtensions.Expressions;
using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.MySql.Expressions;
using EFCore.ReturningExtensions.MySql.Query.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;
using Microting.EntityFrameworkCore.MySql.Infrastructure.Internal;
using Microting.EntityFrameworkCore.MySql.Query.ExpressionVisitors.Internal;
using System.Linq.Expressions;

namespace EFCore.ReturningExtensions.MySql.Query;

internal class MySqlReturningQuerySqlGeneratorFactory(
    QuerySqlGeneratorDependencies dependencies,
    IRelationalTypeMappingSource typeMappingSource,
    IMySqlOptions options)
    : IQuerySqlGeneratorFactory
{
    public QuerySqlGenerator Create()
    {
        return new MySqlReturningQuerySqlGenerator(
            dependencies,
            typeMappingSource,
            options);
    }
}

public class MySqlReturningQuerySqlGenerator(
    QuerySqlGeneratorDependencies dependencies,
    IRelationalTypeMappingSource typeMappingSource,
    IMySqlOptions options)
    : MySqlQuerySqlGenerator(dependencies, typeMappingSource, options)
{
    private const ulong LimitUpperBound = 18446744073709551610;

    protected override void GenerateRootCommand(Expression queryExpression)
    {
        if (queryExpression.ExtractReturningExpression() is { } returningExpression)
        {
            Visit(returningExpression);

            return;
        }

        base.GenerateRootCommand(queryExpression);
    }

    protected virtual Expression VisitReturningDelete(ReturningDeleteExpression expression)
    {
        var deleteExpression = expression.DeleteExpression;

        deleteExpression = (DeleteExpression)new MySqlUpdateConvertingExpressionVisitor().Process(deleteExpression);

        var selectExpression = deleteExpression.SelectExpression;

        if (selectExpression.Offset == null
            && selectExpression.Having == null
            && selectExpression.GroupBy.Count == 0
            //&& selectExpression.Projection.Count == 0
            //&& (selectExpression.Tables.Count == 1 || selectExpression.Orderings.Count == 0 && selectExpression.Limit is null)
            )
        {
            Sql.Append("DELETE");

            Sql.AppendLine().Append("FROM ");

            Visit(deleteExpression.Table);
            GenerateList(selectExpression.Tables, e => Visit(e), sql => sql.AppendLine());

            if (selectExpression.Predicate != null)
            {
                Sql.AppendLine().Append("WHERE ");

                Visit(selectExpression.Predicate);
            }

            GenerateOrderings(selectExpression);
            GenerateLimitOffset(selectExpression);

            Sql.AppendLine().Append("RETURNING ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                var projection = expression.Projections[i];
                Visit(projection);
            }

            return deleteExpression;
        }

        throw new InvalidOperationException(
            RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(nameof(EntityFrameworkQueryableExtensions.ExecuteDelete)));
    }

    protected virtual Expression VisitReturningUpdate(ReturningUpdateExpression expression)
    {
        var updateExpression = expression.UpdateExpression;

        updateExpression = (UpdateExpression)new MySqlUpdateConvertingExpressionVisitor().Process(updateExpression);

        var selectExpression = updateExpression.SelectExpression;

        if (selectExpression.Offset == null
            && selectExpression.Having == null
            //&& selectExpression.Orderings.Count == 0
            && selectExpression.GroupBy.Count == 0
            //&& selectExpression.Projection.Count == 0
            )
        {
            Sql.Append("UPDATE ");

            if (selectExpression.Tables.Count > 1)
            {
                var tables = selectExpression.Tables;

                if (selectExpression.Tables.All(t => !updateExpression.Table.Equals(t is JoinExpressionBase join ? join.Table : t)))
                {
                    Visit(updateExpression.Table);
                    Sql.AppendLine(",");

                    if (tables[0] is not JoinExpressionBase)
                    {
                        tables = tables
                            .Skip(1)
                            .Prepend(new CrossJoinExpression(tables[0]))
                            .ToArray();
                    }
                }

                GenerateList(tables, e => Visit(e), sql => sql.AppendLine());
            }
            else
            {
                Visit(updateExpression.Table);
            }

            var visitor = new TableAliasReplacer(updateExpression.Table.Alias);

            Sql.AppendLine().Append("SET ");
            Visit(visitor.Visit(updateExpression.ColumnValueSetters[0].Column));
            Sql.Append(" = ");
            Visit(visitor.Visit(updateExpression.ColumnValueSetters[0].Value));

            using (Sql.Indent())
            {
                foreach (var columnValueSetter in updateExpression.ColumnValueSetters.Skip(1))
                {
                    Sql.AppendLine(",");
                    Visit(visitor.Visit(columnValueSetter.Column));
                    Sql.Append(" = ");
                    Visit(visitor.Visit(columnValueSetter.Value));
                }
            }

            if (selectExpression.Predicate != null)
            {
                Sql.AppendLine().Append("WHERE ");
                Visit(selectExpression.Predicate);
            }

            GenerateOrderings(selectExpression);
            GenerateLimitOffset(selectExpression);

            Sql.AppendLine().Append("RETURNING ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                var projection = expression.Projections[i];
                Visit(projection);
            }

            return updateExpression;
        }

        throw new InvalidOperationException(
            RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(nameof(EntityFrameworkQueryableExtensions.ExecuteUpdate)));
    }

    protected virtual Expression VisitReturningMerge(ReturningMergeExpression expression)
    {
        throw new InvalidOperationException(
            RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(
                ReturningMergeExpressionExtensions.MergedQueryableMethodInfo.Name));
    }

    protected virtual Expression VisitReturningUpsert(ReturningUpsertExpression expression)
    {
        var table = expression.Table;
        var alias = table.Alias;
        var sourceAlias = $"src_{alias}";

        var tableAliasReplacer = new MergeColumnAliasReplacer(alias, sourceAlias);

        Sql.Append("MERGE INTO ");
        Visit(table);
        Sql.AppendLine();
        Sql.AppendLine("USING ( ");
        using (Sql.Indent())
        {
            if (expression.TableValuesExpression is not null)
            {
                Visit(expression.TableValuesExpression);
            }
            else if (expression.ValuesExpression is not null)
            {
                GenerateValues(expression.ValuesExpression);
            }
        }

        Sql.Append(") AS ");
        Sql.Append($"{Dependencies.SqlGenerationHelper.DelimitIdentifier(sourceAlias)} ");
        if (expression.ValuesExpression is not null)
        {
            Sql.Append("(");
            for (var i = 0; i < expression.ValuesExpression.ColumnNames.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(expression.ValuesExpression.ColumnNames[i]));
            }
            Sql.Append(")");
        }

        Sql.AppendLine();
        Sql.Append("ON ");
        Visit(tableAliasReplacer.Visit(expression.MatchPredicate));

        if (expression.UpdateColumnValueSetters != null!)
        {
            Sql.AppendLine().AppendLine();
            Sql.Append("WHEN MATCHED ");
            if (expression.UpdatePredicate != null!)
            {
                Sql.Append("AND ");
                Visit(tableAliasReplacer.Visit(expression.UpdatePredicate));
                Sql.Append(" ");
            }

            Sql.AppendLine("THEN ");

            if (expression.UpdateColumnValueSetters.Count > 0)
            {
                var updateSetter = expression.UpdateColumnValueSetters;
                Sql.AppendLine("UPDATE SET ");
                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(updateSetter[0].Column.Name));
                Sql.Append(" = ");
                Visit(tableAliasReplacer.Visit(updateSetter[0].Value));
                using (Sql.Indent())
                {
                    foreach (var x in updateSetter.Skip(1))
                    {
                        Sql.AppendLine(",");
                        Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(x.Column.Name));
                        Sql.Append(" = ");
                        Visit(tableAliasReplacer.Visit(x.Value));
                    }
                }
            }
            else
            {
                Sql.AppendLine("DELETE ");
            }
        }

        Sql.AppendLine().AppendLine();
        Sql.Append("WHEN NOT MATCHED BY TARGET ");
        if (expression.InsertPredicate != null!)
        {
            Sql.Append("AND ");
            Visit(new MergeInsertColumnAliasReplacer(sourceAlias).Visit(expression.InsertPredicate));
            Sql.Append(" ");
        }
        Sql.AppendLine("THEN ");
        Sql.Append("INSERT (");
        var insertSetters = expression.InsertColumnValueSetters;
        var aliasVisitor1 = new MergeInsertColumnAliasReplacer("");
        var f = true;
        foreach (var x in insertSetters)
        {
            if (!f) Sql.Append(", ");
            f = false;
            Visit(aliasVisitor1.Visit(x.Column));
        }
        Sql.Append(") VALUES (");
        f = true;
        foreach (var x in insertSetters)
        {
            if (!f) Sql.Append(", ");
            f = false;
            Visit(aliasVisitor1.Visit(x.Value));
        }
        Sql.Append(") ");

        if (expression.DeleteColumnValueSetters != null!)
        {
            Sql.AppendLine().AppendLine();
            Sql.Append("WHEN NOT MATCHED BY SOURCE ");
            if (expression.DeletePredicate != null!)
            {
                Sql.Append("AND ");
                Visit(tableAliasReplacer.Visit(expression.DeletePredicate));
                Sql.Append(" ");
            }

            Sql.AppendLine("THEN ");

            if (expression.DeleteColumnValueSetters.Count > 0)
            {
                Sql.AppendLine("UPDATE SET ");
                var updateSetters2 = expression.DeleteColumnValueSetters;
                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(updateSetters2[0].Column.Name));
                Sql.Append(" = ");
                Visit(tableAliasReplacer.Visit(updateSetters2[0].Value));
                using (Sql.Indent())
                {
                    foreach (var x in updateSetters2.Skip(1))
                    {
                        Sql.AppendLine(",");
                        Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(x.Column.Name));
                        Sql.Append(" = ");
                        Visit(tableAliasReplacer.Visit(x.Value));
                    }
                }
            }
            else
            {
                Sql.AppendLine("DELETE ");
            }
        }

        Sql.AppendLine().AppendLine();

        var returningValuesVisitor = new ReturningColumnAliasReplacer(alias, alias, "OLD");
        Sql.Append("RETURNING ");
        for (var i = 0; i < expression.Projections.Count; i++)
        {
            if (i > 0) Sql.Append(", ");
            Visit(returningValuesVisitor.Visit(expression.Projections[i]));
        }

        return expression;
    }

    protected override Expression VisitColumn(ColumnExpression columnExpression)
    {
        if (columnExpression is DeletedColumnExpression)
        {
            Sql.Append("OLD_VALUE(");
            Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(columnExpression.Name));
            Sql.Append(")");

            return columnExpression;
        }

        return base.VisitColumn(columnExpression);
    }

    protected override Expression VisitExtension(Expression extension)
    {
        return extension switch
        {
            ReturningUpdateExpression outputUpdate => VisitReturningUpdate(outputUpdate),
            ReturningDeleteExpression outputDelete => VisitReturningDelete(outputDelete),
            ReturningMergeExpression outputMerge => VisitReturningMerge(outputMerge),
            ReturningUpsertExpression outputUpsert => VisitReturningUpsert(outputUpsert),
            RowValueExpression rowValue => VisitRowValue(rowValue),
            _ => base.VisitExtension(extension)
        };
    }

    protected override void GenerateLimitOffset(SelectExpression selectExpression)
    {
        if (selectExpression.Limit != null)
        {
            Sql.AppendLine().Append("LIMIT ");
            Visit(selectExpression.Limit);
        }

        if (selectExpression.Offset != null)
        {
            if (selectExpression.Limit == null)
            {
                // if we want to use Skip() without Take() we have to define the upper limit of LIMIT
                Sql.AppendLine().Append($"LIMIT {LimitUpperBound}");
            }

            Sql.Append(" OFFSET ");
            Visit(selectExpression.Offset);
        }
    }

    public class MySqlUpdateConvertingExpressionVisitor : ExpressionVisitor
    {
        public virtual Expression Process(Expression node)
            => node switch
            {
                UpdateExpression updateExpression => VisitUpdate(updateExpression),
                DeleteExpression deleteExpression => VisitDelete(deleteExpression),

                _ => node
            };

        protected virtual Expression VisitUpdate(UpdateExpression updateExpression)
        {
            var select = VisitSelect(updateExpression.SelectExpression, updateExpression.Table.Alias, updateExpression.Table.Table);

            updateExpression = updateExpression.Update(select, updateExpression.ColumnValueSetters);

            return updateExpression;
        }

        protected virtual Expression VisitDelete(DeleteExpression deleteExpression)
        {
            var select = VisitSelect(deleteExpression.SelectExpression, deleteExpression.Table.Alias, deleteExpression.Table.Table);

            deleteExpression = deleteExpression.Update(deleteExpression.Table, select);

            return deleteExpression;
        }

        private SelectExpression VisitSelect(SelectExpression selectExpression, string targetTableAlias, ITableBase targetTable)
        {
            if (selectExpression.Offset != null
                || selectExpression.Having != null
                || selectExpression.GroupBy.Count > 0)
            {
                throw new InvalidOperationException(
                    RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(
                        nameof(EntityFrameworkQueryableExtensions.ExecuteUpdate)));
            }

            var fromItems = new List<TableExpressionBase>();
            SqlExpression? predicate = selectExpression.Predicate;
            SqlExpression? limitExpression = selectExpression.Limit;
            IReadOnlyList<OrderingExpression> orderingExpression = selectExpression.Orderings;

            foreach (var tableBase in selectExpression.Tables)
            {
                switch (tableBase)
                {
                    case TableExpression tableExpression:
                        if (tableExpression.Alias != targetTableAlias)
                        {
                            fromItems.Add(tableExpression);
                        }

                        break;

                    case InnerJoinExpression { Table: { } tableExpression } innerJoinExpression:
                        if (tableExpression.Alias != targetTableAlias)
                        {
                            if (tableExpression is SelectExpression s && s.Tables[0] is TableExpression t && t.Table == targetTable)
                            {
                                if (innerJoinExpression.JoinPredicate is SqlBinaryExpression { Left: ColumnExpression l, Right: ColumnExpression r, OperatorType: ExpressionType.Equal })
                                {
                                    if (l.Name == r.Name)
                                    {
                                        predicate = tableExpression is SelectExpression { Predicate: not null } s1
                                            ? predicate != null
                                                ? new SqlBinaryExpression(
                                                    ExpressionType.AndAlso,
                                                    predicate,
                                                     (SqlExpression)new TableAliasReplacer(targetTableAlias).Visit(s1.Predicate),
                                                    typeof(bool),
                                                    predicate.TypeMapping)
                                                : (SqlExpression)new TableAliasReplacer(targetTableAlias).Visit(s1.Predicate)
                                            : predicate;

                                        limitExpression = tableExpression is SelectExpression { Limit: not null } s2
                                            ? s2.Limit
                                            : limitExpression;

                                        orderingExpression = tableExpression is SelectExpression { Orderings.Count: > 0 } s3
                                            ? [.. orderingExpression, .. new TableAliasReplacer(targetTableAlias).Visit(s3.Orderings)]
                                            : orderingExpression;

                                        continue;
                                    }
                                }
                            }
                            else
                            {
                                fromItems.Add(tableExpression);
                            }

                            predicate = predicate is null
                                ? innerJoinExpression.JoinPredicate
                                : new SqlBinaryExpression(
                                    ExpressionType.AndAlso, predicate, innerJoinExpression.JoinPredicate,
                                    typeof(bool),
                                    innerJoinExpression.JoinPredicate.TypeMapping);
                        }
                        break;

                    default:
                        throw new InvalidOperationException(
                            RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(
                                nameof(EntityFrameworkQueryableExtensions.ExecuteDelete)));
                }
            }

            selectExpression =
                selectExpression.Update(
                    fromItems,
                    predicate,
                    selectExpression.GroupBy,
                    selectExpression.Having,
                    selectExpression.Projection,
                    orderingExpression,
                    selectExpression.Offset,
                    limitExpression);

            return selectExpression;
        }
    }

    private class TableAliasReplacer(string x) : ExpressionVisitor
    {
        public IReadOnlyList<T> Visit<T>(IReadOnlyList<T> orderings) where T : Expression
        {
            return [.. orderings.Select(y => (T)Visit(y))];
        }

        protected override Expression VisitExtension(Expression node)
        {
            if (node is DeletedColumnExpression deletedColumnExpression)
            {
                return new DeletedColumnExpression(
                    deletedColumnExpression.Name,
                    x,
                    deletedColumnExpression.Type,
                    deletedColumnExpression.TypeMapping,
                    deletedColumnExpression.IsNullable);
            }
            if (node is ColumnExpression columnExpression)
            {
                return new ColumnExpression(
                    columnExpression.Name,
                    x,
                    columnExpression.Type,
                    columnExpression.TypeMapping,
                    columnExpression.IsNullable);
            }

            return base.VisitExtension(node);
        }
    }

    private class CustomTableAliasColumnExpression(string tableAlias, ColumnExpression columnExpression)
        : ColumnExpression(
            columnExpression.Name,
            tableAlias,
            columnExpression.Type,
            columnExpression.TypeMapping,
            columnExpression.IsNullable);

    private class ReturningColumnAliasReplacer(string targetTableAlias, string x, string y) : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is DeletedColumnExpression deletedColumnExpression && deletedColumnExpression.TableAlias == targetTableAlias)
            {
                return new CustomTableAliasColumnExpression(
                    y,
                    deletedColumnExpression);
            }
            if (node is ColumnExpression columnExpression && columnExpression.TableAlias == targetTableAlias)
            {
                return new CustomTableAliasColumnExpression(
                    x,
                    columnExpression);
            }

            return base.VisitExtension(node);
        }
    }

    private class MergeInsertColumnAliasReplacer(string x) : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression columnExpression)
            {
                return new ColumnExpression(
                    columnExpression.Name,
                    x,
                    columnExpression.Type,
                    columnExpression.TypeMapping,
                    columnExpression.IsNullable);
            }

            return base.VisitExtension(node);
        }
    }

    private class MergeColumnAliasReplacer(string x, string y) : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is MergeTargetColumnExpression columnExpression1)
            {
                return new ColumnExpression(
                    columnExpression1.Name,
                    x,
                    columnExpression1.Type,
                    columnExpression1.TypeMapping,
                    columnExpression1.IsNullable);
            }
            if (node is MergeSourceColumnExpression columnExpression2)
            {
                return new ColumnExpression(
                    columnExpression2.Name,
                    y,
                    columnExpression2.Type,
                    columnExpression2.TypeMapping,
                    columnExpression2.IsNullable);
            }
            if (node is ColumnExpression columnExpression3)
            {
                return new ColumnExpression(
                    columnExpression3.Name,
                    x,
                    columnExpression3.Type,
                    columnExpression3.TypeMapping,
                    columnExpression3.IsNullable);
            }

            return base.VisitExtension(node);
        }
    }
}