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