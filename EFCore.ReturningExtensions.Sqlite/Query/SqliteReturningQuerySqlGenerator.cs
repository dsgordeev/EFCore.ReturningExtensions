using EFCore.ReturningExtensions.Expressions;
using EFCore.ReturningExtensions.Extensions;
using EFCore.ReturningExtensions.Sqlite.Expressions;
using EFCore.ReturningExtensions.Sqlite.Query.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Sqlite.Query.Internal;
using Microsoft.EntityFrameworkCore.Storage;
using System.Linq.Expressions;

namespace EFCore.ReturningExtensions.Sqlite.Query;

internal class SqliteReturningQuerySqlGeneratorFactory(
    QuerySqlGeneratorDependencies dependencies)
    : IQuerySqlGeneratorFactory
{
    public QuerySqlGenerator Create()
    {
        return new SqliteReturningQuerySqlGenerator(dependencies);
    }
}

public class SqliteReturningQuerySqlGenerator(
    QuerySqlGeneratorDependencies dependencies)
    : SqliteQuerySqlGenerator(dependencies)
{
    protected override void GenerateRootCommand(Expression queryExpression)
    {
        if (queryExpression.ExtractReturningExpression() is { } returningExpression)
        {
            Visit(returningExpression);

            return;
        }

        base.GenerateRootCommand(queryExpression);
    }

    protected virtual Expression VisitReturningUpdate(ReturningUpdateExpression expression)
    {
        var updateExpression = expression.UpdateExpression;

        var selectExpression = updateExpression.SelectExpression;

        if (selectExpression is
            {
                Offset: null,
                Limit: null,
                Having: null,
                Orderings: [],
                GroupBy: [],
                // Projection: [],
            }
            && (selectExpression.Tables.Count == 1
                || !ReferenceEquals(selectExpression.Tables[0], updateExpression.Table)
                || selectExpression.Tables[1] is InnerJoinExpression
                || selectExpression.Tables[1] is CrossJoinExpression))
        {
            Sql.Append("UPDATE ");

            Visit(updateExpression.Table);

            Sql.AppendLine();
            Sql.Append("SET ");

            for (var i = 0; i < updateExpression.ColumnValueSetters.Count; i++)
            {
                if (i == 1)
                {
                    Sql.IncrementIndent();
                }

                if (i > 0)
                {
                    Sql.AppendLine(",");
                }

                var (column, value) = updateExpression.ColumnValueSetters[i];

                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(column.Name)).Append(" = ");
                Visit(value);
            }

            if (updateExpression.ColumnValueSetters.Count > 1)
            {
                Sql.DecrementIndent();
            }

            var predicate = selectExpression.Predicate;
            var firstTablePrinted = false;
            if (selectExpression.Tables.Count > 1)
            {
                Sql.AppendLine().Append("FROM ");
                foreach (var t in selectExpression.Tables)
                {
                    var table = t;
                    var joinExpression = table as JoinExpressionBase;

                    if (updateExpression.Table.Alias == (joinExpression?.Table.Alias ?? table.Alias))
                    {
                        LiftPredicate(table);
                        continue;
                    }

                    if (firstTablePrinted)
                    {
                        Sql.AppendLine();
                    }
                    else
                    {
                        firstTablePrinted = true;
                        LiftPredicate(table);
                        table = joinExpression?.Table ?? table;
                    }

                    Visit(table);

                    void LiftPredicate(TableExpressionBase joinTable)
                    {
                        if (joinTable is PredicateJoinExpressionBase predicateJoinExpression)
                        {
                            predicate = predicate == null
                                ? predicateJoinExpression.JoinPredicate
                                : new SqlBinaryExpression(
                                    ExpressionType.AndAlso,
                                    predicateJoinExpression.JoinPredicate,
                                    predicate,
                                    typeof(bool),
                                    predicate.TypeMapping);
                        }
                    }
                }
            }

            if (predicate != null)
            {
                Sql.AppendLine().Append("WHERE ");
                Visit(predicate);
            }

            Sql.AppendLine().Append("RETURNING ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Visit(new TableAliasCleaner().Visit(expression.Projections[i].Expression));
            }

            return updateExpression;
        }

        throw new InvalidOperationException(
            RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(
                nameof(EntityFrameworkQueryableExtensions.ExecuteUpdate)));
    }

    protected virtual Expression VisitReturningDelete(ReturningDeleteExpression expression)
    {
        var deleteExpression = expression.DeleteExpression;

        var selectExpression = deleteExpression.SelectExpression;

        if (selectExpression is
            {
                Tables: [_],
                GroupBy: [],
                Having: null,
                // Projection: [],
                Orderings: [],
                Offset: null,
                Limit: null
            }
            // && table.Equals(deleteExpression.Table)
            )
        {
            Sql.Append("DELETE FROM ");
            Visit(deleteExpression.Table);

            if (selectExpression.Predicate != null)
            {
                Sql.AppendLine().Append("WHERE ");
                Visit(selectExpression.Predicate);
            }

            Sql.AppendLine().Append("RETURNING ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                var projection = expression.Projections[i];
                Visit(new TableAliasCleaner().Visit(projection));
            }

            return deleteExpression;
        }

        throw new InvalidOperationException(
            RelationalStrings.ExecuteOperationWithUnsupportedOperatorInSqlGeneration(
                nameof(EntityFrameworkQueryableExtensions.ExecuteDelete)));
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

        var oldColumnCollector = new DeletedColumnCollector(alias);
        foreach (var projection in expression.Projections)
        {
            oldColumnCollector.Visit(projection);
        }

        if (oldColumnCollector.DeletedColumns.Count > 0)
        {
            throw new NotSupportedException(
                "SQLite does not support returning pre-update (OLD) values in an atomic single-query upsert.");
        }

        var conflictKeyColumns = UniqueColumnCollector.ExtractColumns(alias, [expression.MatchPredicate]);

        // Resolve insert column names from either ValuesExpression or TableValuesExpression
        IReadOnlyList<string> insertColumnNames = expression.ValuesExpression is not null
            ? expression.ValuesExpression.ColumnNames
            : ((SelectExpression)expression.TableValuesExpression!).Projection
                .Select(p => p.Alias ?? (p.Expression as ColumnExpression)?.Name
                    ?? throw new InvalidOperationException("Unable to determine target column name from TableValuesExpression projection."))
                .ToList();

        // INSERT INTO "table" AS "alias" ("col1", "col2", ...)
        Sql.Append("INSERT INTO ");
        Visit(table);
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
            // Mandatory in SQLite when ON CONFLICT follows a SELECT statement to avoid JOIN ON parsing ambiguity
            Sql.AppendLine("WHERE true");
        }

        // ON CONFLICT ("key1", "key2")
        Sql.Append("ON CONFLICT (");
        for (var i = 0; i < conflictKeyColumns.Count; i++)
        {
            if (i > 0) Sql.Append(", ");
            Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(conflictKeyColumns[i].Name));
        }
        Sql.Append(") ");

        // DO UPDATE SET ... | DO NOTHING
        if (expression.UpdateColumnValueSetters is { Count: > 0 } updateSetters)
        {
            var excludedAliasReplacer = new MergeColumnAliasReplacer(alias, "excluded");

            Sql.AppendLine("DO UPDATE SET");
            using (Sql.Indent())
            {
                for (var i = 0; i < updateSetters.Count; i++)
                {
                    if (i > 0) Sql.AppendLine(",");
                    Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(updateSetters[i].Column.Name));
                    Sql.Append(" = ");
                    Visit(excludedAliasReplacer.Visit(updateSetters[i].Value));
                }
            }

            if (expression.UpdatePredicate is not null)
            {
                Sql.AppendLine();
                Sql.Append("WHERE ");
                Visit(excludedAliasReplacer.Visit(expression.UpdatePredicate));
            }
        }
        else
        {
            Sql.Append("DO NOTHING");
        }

        Sql.AppendLine();

        // RETURNING clause (SQLite 3.35.0+ supports NEW values only)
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
        if (columnExpression.TableAlias.Length > 0)
        {
            Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(columnExpression.TableAlias));
            Sql.Append(".");
        }

        Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(columnExpression.Name));

        return columnExpression;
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

    private class AliasFreeColumnExpression(ColumnExpression columnExpression)
        : ColumnExpression(
            columnExpression.Name,
            string.Empty,
            columnExpression.Type,
            columnExpression.TypeMapping,
            columnExpression.IsNullable);

    private class TableAliasCleaner : ExpressionVisitor
    {
        protected override Expression VisitExtension(Expression node)
        {
            if (node is ColumnExpression columnExpression)
            {
                return new AliasFreeColumnExpression(columnExpression);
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