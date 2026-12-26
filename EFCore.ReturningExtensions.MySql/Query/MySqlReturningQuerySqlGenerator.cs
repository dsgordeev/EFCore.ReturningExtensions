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

        var oldColumnCollector = new DeletedColumnCollector(alias);
        foreach (var projection in expression.Projections)
        {
            oldColumnCollector.Visit(projection);
        }

        var requiresOldValues = oldColumnCollector.DeletedColumns.Count > 0;

        // Resolve insert column names from either ValuesExpression or TableValuesExpression
        IReadOnlyList<string> insertColumnNames = expression.ValuesExpression is not null
            ? expression.ValuesExpression.ColumnNames
            : ((SelectExpression)expression.TableValuesExpression!).Projection
                .Select(p => p.Alias ?? (p.Expression as ColumnExpression)?.Name
                    ?? throw new InvalidOperationException("Unable to determine target column name from TableValuesExpression projection."))
                .ToList();

        // MariaDB does not allow table aliases on INSERT INTO target_table
        Sql.Append("INSERT INTO ");
        Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(table.Name));
        Sql.Append(" (");
        for (var i = 0; i < insertColumnNames.Count; i++)
        {
            if (i > 0) Sql.Append(", ");
            Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(insertColumnNames[i]));
        }
        Sql.AppendLine(")");

        // Source rows: either VALUES (...) or SELECT ...
        if (expression.ValuesExpression is not null)
        {
            GenerateValues(expression.ValuesExpression);
            Sql.AppendLine();
        }
        else if (expression.TableValuesExpression is not null)
        {
            Visit(expression.TableValuesExpression);
            Sql.AppendLine();
        }

        // ON DUPLICATE KEY UPDATE
        if (expression.UpdateColumnValueSetters is { Count: > 0 } updateSetters)
        {
            var mariaDbUpdateVisitor = new MariaDbUpsertUpdateVisitor(
                alias,
                sourceAlias,
                Dependencies.SqlGenerationHelper,
                Visit);

            Sql.AppendLine("ON DUPLICATE KEY UPDATE");
            using (Sql.Indent())
            {
                for (var i = 0; i < updateSetters.Count; i++)
                {
                    if (i > 0) Sql.AppendLine(",");
                    var colIdentifier = Dependencies.SqlGenerationHelper.DelimitIdentifier(updateSetters[i].Column.Name);
                    Sql.Append(colIdentifier);
                    Sql.Append(" = ");

                    if (expression.UpdatePredicate is not null)
                    {
                        // MariaDB has no WHERE on ON DUPLICATE KEY UPDATE; emulate with IF(pred, new_val, `col`)
                        Sql.Append("IF(");
                        mariaDbUpdateVisitor.Visit(expression.UpdatePredicate);
                        Sql.Append(", ");
                        mariaDbUpdateVisitor.Visit(updateSetters[i].Value);
                        Sql.Append(", ");
                        Sql.Append(colIdentifier);
                        Sql.Append(")");
                    }
                    else
                    {
                        mariaDbUpdateVisitor.Visit(updateSetters[i].Value);
                    }
                }
            }
        }
        else
        {
            // MariaDB equivalent of DO NOTHING: no-op self-assignment on a conflict key column
            var conflictKeyColumns = UniqueColumnCollector.ExtractColumns(alias, [expression.MatchPredicate]);
            var noOpCol = Dependencies.SqlGenerationHelper.DelimitIdentifier(conflictKeyColumns[0].Name);
            Sql.Append($"ON DUPLICATE KEY UPDATE {noOpCol} = {noOpCol}");
        }

        Sql.AppendLine();

        // RETURNING clause (MariaDB 10.5+ for NEW values, 13.0+ for OLD_VALUE())
        var returningVisitor = new MariaDbReturningVisitor(
            alias,
            Dependencies.SqlGenerationHelper,
            Visit);

        Sql.Append("RETURNING ");
        for (var i = 0; i < expression.Projections.Count; i++)
        {
            if (i > 0) Sql.Append(", ");
            returningVisitor.Visit(expression.Projections[i]);
        }

        return expression;
    }

    private sealed class MariaDbUpsertUpdateVisitor(
        string targetAlias,
        string sourceAlias,
        ISqlGenerationHelper sqlHelper,
        Func<Expression, Expression> baseVisit) : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression columnExpression)
            {
                return VisitColumn(columnExpression);
            }

            return base.VisitExtension(node);
        }

        private Expression VisitColumn(ColumnExpression columnExpression)
        {
            if (columnExpression.TableAlias == sourceAlias)
            {
                // Translate source column references into VALUES(`col_name`)
                baseVisit(new SqlFragmentExpression(
                    $"VALUES({sqlHelper.DelimitIdentifier(columnExpression.Name)})"));
                return columnExpression;
            }

            if (columnExpression.TableAlias == targetAlias)
            {
                // Target table has no alias in MariaDB INSERT; emit bare delimited column name
                baseVisit(new SqlFragmentExpression(
                    sqlHelper.DelimitIdentifier(columnExpression.Name)));
                return columnExpression;
            }

            return baseVisit(columnExpression);
        }
    }

    private sealed class MariaDbReturningVisitor(
        string targetAlias,
        ISqlGenerationHelper sqlHelper,
        Func<Expression, Expression> baseVisit) : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression columnExpression)
            {
                return VisitColumn(columnExpression);
            }

            return base.VisitExtension(node);
        }

        private Expression VisitColumn(ColumnExpression columnExpression)
        {
            // Adjust the Deleted/Old marker check to match how DeletedColumnCollector identifies old columns
            if (columnExpression.TableAlias == "OLD" || columnExpression.Name.StartsWith("OLD_", StringComparison.Ordinal))
            {
                var rawName = columnExpression.Name.StartsWith("OLD_", StringComparison.Ordinal)
                    ? columnExpression.Name[4..]
                    : columnExpression.Name;

                baseVisit(new SqlFragmentExpression(
                    $"OLD_VALUE({sqlHelper.DelimitIdentifier(rawName)})"));
                return columnExpression;
            }

            if (columnExpression.TableAlias == targetAlias)
            {
                // Post-update value in MariaDB RETURNING uses the bare column name
                baseVisit(new SqlFragmentExpression(
                    sqlHelper.DelimitIdentifier(columnExpression.Name)));
                return columnExpression;
            }

            return baseVisit(columnExpression);
        }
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

    private sealed class DeletedColumnCollector(string targetTableAlias) : ExpressionVisitor
    {
        public List<DeletedColumnExpression> DeletedColumns { get; } = [];

        protected override Expression VisitExtension(Expression node)
        {
            if (node is DeletedColumnExpression deletedCol && deletedCol.TableAlias == targetTableAlias)
            {
                DeletedColumns.Add(deletedCol);
                return node;
            }

            return base.VisitExtension(node);
        }
    }

    private sealed class UniqueColumnCollector : ExpressionVisitor
    {
        private readonly string _targetTableAlias;
        private readonly List<ColumnExpression> _columns = [];
        private readonly HashSet<string> _visited = [];

        private UniqueColumnCollector(string targetTableAlias)
        {
            _targetTableAlias = targetTableAlias;
        }

        public static List<ColumnExpression> ExtractColumns(string targetTableAlias, IEnumerable<Expression> expressions)
        {
            var visitor = new UniqueColumnCollector(targetTableAlias);

            foreach (var expression in expressions)
            {
                visitor.Visit(expression);
            }

            return visitor._columns;
        }

        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression c && c.TableAlias == _targetTableAlias)
            {
                if (!_visited.Contains(c.Name))
                {
                    _columns.Add(c);
                    _visited.Add(c.Name);
                }

                return node;
            }

            return base.VisitExtension(node);
        }
    }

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