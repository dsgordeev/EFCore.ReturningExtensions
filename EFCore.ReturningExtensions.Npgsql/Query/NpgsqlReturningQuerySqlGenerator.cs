using EFCore.ReturningExtensions.Expressions;
using EFCore.ReturningExtensions.Npgsql.Expressions;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Query.Expressions.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Query.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Storage.Internal.Mapping;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using EFCore.ReturningExtensions.Npgsql.Query.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace EFCore.ReturningExtensions.Npgsql.Query;

internal class NpgsqlReturningQuerySqlGeneratorFactory(
    QuerySqlGeneratorDependencies dependencies,
    IRelationalTypeMappingSource typeMappingSource,
    INpgsqlSingletonOptions npgsqlSingletonOptions)
    : IQuerySqlGeneratorFactory
{
    public QuerySqlGenerator Create()
    {
        return new NpgsqlReturningQuerySqlGenerator(
            dependencies,
            typeMappingSource,
            npgsqlSingletonOptions.ReverseNullOrderingEnabled,
            npgsqlSingletonOptions.PostgresVersion);
    }
}

public class NpgsqlReturningQuerySqlGenerator(
    QuerySqlGeneratorDependencies dependencies,
    IRelationalTypeMappingSource typeMappingSource,
    bool reverseNullOrderingEnabled,
    Version postgresVersion)
    : NpgsqlQuerySqlGenerator(
        dependencies,
        typeMappingSource,
        reverseNullOrderingEnabled,
        postgresVersion)
{
    private readonly Version _postgresVersion = postgresVersion;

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

        if (selectExpression.Offset == null
            && selectExpression.Limit == null
            && selectExpression.Having == null
            && selectExpression.Orderings.Count == 0
            && selectExpression.GroupBy.Count == 0
            //&& selectExpression.Projection.Count == 0
            && (selectExpression.Tables.Count == 1
                || !ReferenceEquals(selectExpression.Tables[0], updateExpression.Table)
                || selectExpression.Tables[1] is InnerJoinExpression
                || selectExpression.Tables[1] is CrossJoinExpression))
        {
            Sql.Append("UPDATE ");
            Visit(updateExpression.Table);
            Sql.AppendLine();
            Sql.Append("SET ");
            Sql.Append(
                $"{Dependencies.SqlGenerationHelper.DelimitIdentifier(updateExpression.ColumnValueSetters[0].Column.Name)} = ");
            Visit(updateExpression.ColumnValueSetters[0].Value);
            using (Sql.Indent())
            {
                foreach (var columnValueSetter in updateExpression.ColumnValueSetters.Skip(1))
                {
                    Sql.AppendLine(",");
                    Sql.Append($"{Dependencies.SqlGenerationHelper.DelimitIdentifier(columnValueSetter.Column.Name)} = ");
                    Visit(columnValueSetter.Value);
                }
            }

            var predicate = selectExpression.Predicate;
            var firstTable = true;
            OuterReferenceFindingExpressionVisitor? visitor = null;

            List<TableExpressionBase> tables = [.. selectExpression.Tables];

            if (_postgresVersion.Major <= 17)
            {
                var tableAlias = tables.LastOrDefault() is JoinExpressionBase jsonExpression
                    ? jsonExpression.Table.Alias!
                    : selectExpression.Tables[0].Alias!;

                var entityType = updateExpression.Table.Table.EntityTypeMappings
                    .Select(m => m.TypeBase.ContainingEntityType)
                    .FirstOrDefault()!.ClrType;

                var model = updateExpression.Table.Table.Model.Model;
                var keys = model.FindEntityType(entityType)!.FindPrimaryKey()!.Properties;

                var joinPredicate = (
                    from key in keys
                    let left = new ColumnExpression(key.Name, tableAlias, key.ClrType, key.GetRelationalTypeMapping(), key.IsNullable)
                    let right = new ColumnExpression(key.Name, "OLD", key.ClrType, key.GetRelationalTypeMapping(), key.IsNullable)
                    select new SqlBinaryExpression(ExpressionType.Equal, left, right, typeof(bool), NpgsqlBoolTypeMapping.Default))
                    .Aggregate<SqlBinaryExpression, SqlBinaryExpression?>(null, (current, equality) =>
                        current == null
                        ? equality
                        : new SqlBinaryExpression(ExpressionType.Equal, current, equality, typeof(bool), NpgsqlBoolTypeMapping.Default));

                var sqlAliasManagerField = typeof(SelectExpression).GetField("_sqlAliasManager",
                    BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField);
                var sqlAliasManager = (SqlAliasManager)sqlAliasManagerField!.GetValue(updateExpression.SelectExpression)!;

                tables.Add(new InnerJoinExpression(
                    updateExpression.SelectExpression
                        .Tables[0]
                        .Clone("OLD", new CloningExpressionVisitor(sqlAliasManager)),
                    joinPredicate!
                ));
            }

            if (tables.Count > 1)
            {
                Sql.AppendLine().Append("FROM ");

                for (var i = 0; i < tables.Count; i++)
                {
                    var table = tables[i];
                    var joinExpression = table as JoinExpressionBase;

                    if (updateExpression.Table.Alias == (joinExpression?.Table.Alias ?? table.Alias))
                    {
                        LiftPredicate(table);
                        continue;
                    }

                    visitor ??= new OuterReferenceFindingExpressionVisitor(updateExpression.Table);

                    // PostgreSQL doesn't support referencing the main update table from anywhere except for the UPDATE WHERE clause.
                    // This specifically makes it impossible to have joins which reference the main table in their predicate (ON ...).
                    // Because of this, we detect all such inner joins and lift their predicates to the main WHERE clause (where a reference to the
                    // main table is allowed), producing UPDATE ... FROM x, y WHERE y.foreign_key = x.id instead of INNER JOIN ... ON.
                    if (firstTable)
                    {
                        LiftPredicate(table);
                        table = joinExpression?.Table ?? table;
                    }
                    else if (joinExpression is InnerJoinExpression innerJoinExpression
                             && visitor.ContainsReferenceToMainTable(innerJoinExpression.JoinPredicate))
                    {
                        LiftPredicate(innerJoinExpression);

                        Sql.AppendLine(",");
                        using (Sql.Indent())
                        {
                            Visit(innerJoinExpression.Table);
                        }

                        continue;
                    }

                    if (firstTable)
                    {
                        firstTable = false;
                    }
                    else
                    {
                        Sql.AppendLine();
                    }

                    Visit(table);

                    void LiftPredicate(TableExpressionBase joinTable)
                    {
                        if (joinTable is PredicateJoinExpressionBase predicateJoinExpression)
                        {
                            //Check.DebugAssert(joinExpression is not LeftJoinExpression, "Cannot lift predicate for left join");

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
                var projection = expression.Projections[i];
                Visit(new ReturningColumnAliasReplacer(updateExpression.Table.Alias, updateExpression.Table.Alias, "OLD").Visit(projection));
            }

            return expression;
        }

        throw new InvalidOperationException();
    }

    protected virtual Expression VisitReturningDelete(ReturningDeleteExpression expression)
    {
        var deleteExpression = expression.DeleteExpression;

        if (expression.DeleteExpression.SelectExpression.Projection.Count > 0)
        {
            deleteExpression = deleteExpression.Update(
                deleteExpression.Table,
                deleteExpression.SelectExpression.Update(
                    deleteExpression.SelectExpression.Tables,
                    deleteExpression.SelectExpression.Predicate,
                    deleteExpression.SelectExpression.GroupBy,
                    deleteExpression.SelectExpression.Having,
                    projections: [],
                    deleteExpression.SelectExpression.Orderings,
                    deleteExpression.SelectExpression.Offset,
                    deleteExpression.SelectExpression.Limit));
        }

        var pgDeleteExpression = (PgDeleteExpression)
            new NpgsqlDeleteConvertingExpressionVisitor().Process(deleteExpression);

        Sql.Append("DELETE FROM ");
        Visit(pgDeleteExpression.Table);

        if (pgDeleteExpression.FromItems.Count > 0)
        {
            Sql.AppendLine().Append("USING ");
            GenerateList(pgDeleteExpression.FromItems, t => Visit(t), sql => sql.Append(", "));
        }

        if (pgDeleteExpression.Predicate != null)
        {
            Sql.AppendLine().Append("WHERE ");
            Visit(pgDeleteExpression.Predicate);
        }

        Sql.AppendLine().Append("RETURNING ");
        for (var i = 0; i < expression.Projections.Count; i++)
        {
            if (i > 0) Sql.Append(", ");
            var projection = expression.Projections[i];
            Visit(new ReturningColumnAliasReplacer(pgDeleteExpression.Table.Alias, pgDeleteExpression.Table.Alias, "OLD").Visit(projection));
        }

        return pgDeleteExpression;
    }

    protected virtual Expression VisitReturningMerge(ReturningMergeExpression expression)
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
        var useCteWithMerge = requiresOldValues && _postgresVersion.Major <= 17;

        const string oldAlias = "OLD";

        var joinKeyColumns = new List<ColumnExpression>();

        if (useCteWithMerge)
        {
            var columns = UniqueColumnCollector.ExtractColumns(alias, [expression.MatchPredicate]);
            joinKeyColumns.AddRange(columns);

            var prevColumns = joinKeyColumns
                .Concat(oldColumnCollector.DeletedColumns)
                .GroupBy(c => c.Name)
                .Select(g => g.First())
                .ToList();

            Sql.Append("WITH ");
            Sql.Append(oldAlias);
            Sql.AppendLine(" AS (");
            using (Sql.Indent())
            {
                Sql.Append("SELECT ");
                for (var i = 0; i < prevColumns.Count; i++)
                {
                    if (i > 0) Sql.Append(", ");
                    Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(prevColumns[i].Name));
                }
                Sql.AppendLine();
                Sql.Append("FROM ");
                Sql.AppendLine(Dependencies.SqlGenerationHelper.DelimitIdentifier(table.Name));
            }
            Sql.AppendLine("),");
            Sql.Append(alias);
            Sql.AppendLine(" AS (");
            Sql.Indent();
        }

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

        if (!useCteWithMerge)
        {
            var returningValuesVisitor = new ReturningColumnAliasReplacer(alias, alias, "OLD");
            Sql.Append("RETURNING ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Visit(returningValuesVisitor.Visit(expression.Projections[i]));
            }
        }
        else
        {
            var columns = UniqueColumnCollector.ExtractColumns(alias, expression.Projections);
            Sql.Append("RETURNING ");
            for (var i = 0; i < columns.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Visit(columns[i]);
            }
            var mergeActionName = MergeActionColumnCollector.MergeActionName(columns, expression.Projections);
            if (mergeActionName != null)
            {
                Sql.Append($", merge_action() AS {Dependencies.SqlGenerationHelper.DelimitIdentifier(mergeActionName)}");
            }

            Sql.DecrementIndent();
            Sql.AppendLine();
            Sql.AppendLine(")");


            ExpressionVisitor returningValuesVisitor = mergeActionName == null
                ? new ReturningColumnAliasReplacer(alias, alias, oldAlias)
                : new CteReturningColumnAliasReplacer(alias, alias, oldAlias, mergeActionName);
            Sql.Append("SELECT ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Visit(returningValuesVisitor.Visit(expression.Projections[i]));
            }

            Sql.AppendLine();
            Sql.Append("FROM ");
            Sql.AppendLine(alias);

            Sql.Append("LEFT JOIN ");
            Sql.Append(oldAlias);
            Sql.Append(" ON ");
            for (var i = 0; i < joinKeyColumns.Count; i++)
            {
                if (i > 0) Sql.Append(" AND ");
                var keyName = joinKeyColumns[i].Name;
                Sql.Append(oldAlias);
                Sql.Append(".");
                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(keyName));
                Sql.Append(" = ");
                Sql.Append(alias);
                Sql.Append(".");
                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(keyName));
            }
        }

        return expression;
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
        var useCteWithMerge = requiresOldValues && _postgresVersion.Major <= 17;

        const string oldAlias = "OLD";

        var joinKeyColumns = new List<ColumnExpression>();

        if (useCteWithMerge)
        {
            var columns = UniqueColumnCollector.ExtractColumns(alias, [expression.MatchPredicate]);
            joinKeyColumns.AddRange(columns);

            var prevColumns = joinKeyColumns
                .Concat(oldColumnCollector.DeletedColumns)
                .GroupBy(c => c.Name)
                .Select(g => g.First())
                .ToList();

            Sql.Append("WITH ");
            Sql.Append(oldAlias);
            Sql.AppendLine(" AS (");
            using (Sql.Indent())
            {
                Sql.Append("SELECT ");
                for (var i = 0; i < prevColumns.Count; i++)
                {
                    if (i > 0) Sql.Append(", ");
                    Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(prevColumns[i].Name));
                }
                Sql.AppendLine();
                Sql.Append("FROM ");
                Sql.AppendLine(Dependencies.SqlGenerationHelper.DelimitIdentifier(table.Name));
            }
            Sql.AppendLine("),");
            Sql.Append(alias);
            Sql.AppendLine(" AS (");
            Sql.Indent();
        }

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

        if (!useCteWithMerge)
        {
            var returningValuesVisitor = new ReturningColumnAliasReplacer(alias, alias, "OLD");
            Sql.Append("RETURNING ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Visit(returningValuesVisitor.Visit(expression.Projections[i]));
            }
        }
        else
        {
            var columns = UniqueColumnCollector.ExtractColumns(alias, expression.Projections);
            Sql.Append("RETURNING ");
            for (var i = 0; i < columns.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Visit(columns[i]);
            }
            var mergeActionName = MergeActionColumnCollector.MergeActionName(columns, expression.Projections);
            if (mergeActionName != null)
            {
                Sql.Append($", merge_action() AS {Dependencies.SqlGenerationHelper.DelimitIdentifier(mergeActionName)}");
            }

            Sql.DecrementIndent();
            Sql.AppendLine();
            Sql.AppendLine(")");


            ExpressionVisitor returningValuesVisitor = mergeActionName == null
                ? new ReturningColumnAliasReplacer(alias, alias, oldAlias)
                : new CteReturningColumnAliasReplacer(alias, alias, oldAlias, mergeActionName);
            Sql.Append("SELECT ");
            for (var i = 0; i < expression.Projections.Count; i++)
            {
                if (i > 0) Sql.Append(", ");
                Visit(returningValuesVisitor.Visit(expression.Projections[i]));
            }

            Sql.AppendLine();
            Sql.Append("FROM ");
            Sql.AppendLine(alias);

            Sql.Append("LEFT JOIN ");
            Sql.Append(oldAlias);
            Sql.Append(" ON ");
            for (var i = 0; i < joinKeyColumns.Count; i++)
            {
                if (i > 0) Sql.Append(" AND ");
                var keyName = joinKeyColumns[i].Name;
                Sql.Append(oldAlias);
                Sql.Append(".");
                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(keyName));
                Sql.Append(" = ");
                Sql.Append(alias);
                Sql.Append(".");
                Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(keyName));
            }
        }

        return expression;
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

    private void GenerateList<T>(
        IReadOnlyList<T> items,
        Action<T> generationAction,
        Action<IRelationalCommandBuilder>? joinAction = null)
    {
        joinAction ??= (isb => isb.Append(", "));

        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0)
            {
                joinAction(Sql);
            }

            generationAction(items[i]);
        }
    }

    protected override Expression VisitColumn(ColumnExpression columnExpression)
    {
        if (columnExpression.TableAlias.Length > 0)
        {
            Sql.Append(columnExpression.TableAlias is "NEW" or "OLD"
                ? columnExpression.TableAlias
                : Dependencies.SqlGenerationHelper.DelimitIdentifier(columnExpression.TableAlias));

            Sql.Append(".");
        }

        Sql.Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(columnExpression.Name));

        return columnExpression;
    }

    protected override Expression VisitTable(TableExpression tableExpression)
    {
        Sql
            .Append(Dependencies.SqlGenerationHelper.DelimitIdentifier(tableExpression.Name, tableExpression.Schema))
            .Append(AliasSeparator);

        Sql.Append(tableExpression.Alias == "OLD"
            ? tableExpression.Alias
            : Dependencies.SqlGenerationHelper.DelimitIdentifier(tableExpression.Alias));

        return tableExpression;
    }

    private class CustomTableAliasColumnExpression(string tableAlias, ColumnExpression columnExpression)
        : ColumnExpression(
            columnExpression.Name,
            tableAlias,
            columnExpression.Type,
            columnExpression.TypeMapping,
            columnExpression.IsNullable);

    private sealed class OuterReferenceFindingExpressionVisitor(TableExpression mainTable) : ExpressionVisitor
    {
        private bool _containsReference;

        public bool ContainsReferenceToMainTable(SqlExpression sqlExpression)
        {
            _containsReference = false;

            Visit(sqlExpression);

            return _containsReference;
        }

        [return: NotNullIfNotNull(nameof(expression))]
        public override Expression? Visit(Expression? expression)
        {
            if (_containsReference)
            {
                return expression;
            }

            if (expression is ColumnExpression { TableAlias: var tableAlias }
                && tableAlias == mainTable.Alias)
            {
                _containsReference = true;

                return expression;
            }

            return base.Visit(expression);
        }
    }

    private sealed class CloningExpressionVisitor(SqlAliasManager? sqlAliasManager) : ExpressionVisitor
    {
        private readonly Dictionary<string, string> _tableAliasMap = [];

        [return: NotNullIfNotNull(nameof(expression))]
        public override Expression? Visit(Expression? expression)
        {
            switch (expression)
            {
                case ShapedQueryExpression shapedQuery:
                    return shapedQuery.UpdateQueryExpression(Visit(shapedQuery.QueryExpression));

                case TableExpressionBase table:
                    {
                        var newTableAlias = table.Alias;
                        if (sqlAliasManager is not null && table.Alias is not null)
                        {
                            newTableAlias = sqlAliasManager.GenerateTableAlias(table.Alias);
                            _tableAliasMap[table.Alias] = newTableAlias;
                        }

                        return table is SelectExpression select
                            ? select.Clone(newTableAlias, this)
                            : table.Clone(newTableAlias, this);
                    }

                case ColumnExpression column when _tableAliasMap.TryGetValue(column.TableAlias, out var newTableAlias):
                    return new ColumnExpression(column.Name, newTableAlias, column.Type, column.TypeMapping, column.IsNullable);

                case StructuralTypeProjectionExpression:
                    var result = (StructuralTypeProjectionExpression)base.Visit(expression);

                    // TableMap aliases are not stored in form of expression so we need to update them manually
                    var tableMapChanged = false;
                    var newTableMap = result.TableMap.ToDictionary(x => x.Key, x => x.Value);
                    foreach (var (oldAlias, newAlias) in _tableAliasMap)
                    {
                        var match = newTableMap.FirstOrDefault(x => x.Value == oldAlias).Key;
                        if (match != null)
                        {
                            newTableMap[match] = newAlias;
                            tableMapChanged = true;
                        }
                    }

                    return tableMapChanged
                        ? result.UpdateTableMap(newTableMap)
                        : result;

                default:
                    return base.Visit(expression);
            }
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

    private class CteReturningColumnAliasReplacer(string targetTableAlias, string x, string y, string mergeActionName) : ExpressionVisitor
    {
        private readonly HashSet<Assembly> _knownTypes = [typeof(Expression).Assembly, typeof(SqlExpression).Assembly];
        private readonly ExpressionPrinter _printer = new();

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
            if (node is ColumnExpression)
            {
                return node;
            }
            if (node is SqlFunctionExpression { Name: "merge_action()" } function)
            {
                return new ColumnExpression(
                    mergeActionName,
                    targetTableAlias,
                    function.Type,
                    function.TypeMapping,
                    false
                );
            }
            if (node is SqlFragmentExpression { Sql: "merge_action()" } fragment)
            {
                return new ColumnExpression(
                    mergeActionName,
                    targetTableAlias,
                    fragment.Type,
                    fragment.TypeMapping,
                    false
                );
            }
            if (node is SqlExpression sqlNode && _knownTypes.Contains(sqlNode.GetType().Assembly) && _printer.PrintExpression(sqlNode, "merge_action()".Length) == "merge_action")
            {
                return new ColumnExpression(
                    mergeActionName,
                    targetTableAlias,
                    typeof(string),
                    sqlNode.TypeMapping,
                    false
                );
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

    private sealed class MergeActionColumnCollector : ExpressionVisitor
    {
        private readonly HashSet<Assembly> _knownTypes = [typeof(Expression).Assembly, typeof(SqlExpression).Assembly];
        private readonly ExpressionPrinter _printer = new();

        private bool _hasMergeActions;

        private MergeActionColumnCollector()
        {
        }

        public static string? MergeActionName(
            IEnumerable<ColumnExpression> columns,
            IEnumerable<Expression> expressions)
        {
            var visitor = new MergeActionColumnCollector();

            var names = columns.Select(x => x.Name).ToHashSet();

            foreach (var expression in expressions)
            {
                visitor.Visit(expression);
                if (visitor._hasMergeActions)
                {
                    var i = 0;
                    while (names.Contains($"a{i}"))
                    {
                        i++;
                    }
                    return $"a{i}";
                }
            }

            return null;
        }

        protected override Expression VisitExtension(Expression node)
        {
            if (node is SqlFunctionExpression { Name: "merge_action()" })
            {
                _hasMergeActions = true;

                return node;
            }
            if (node is SqlFragmentExpression { Sql: "merge_action()" })
            {
                _hasMergeActions = true;

                return node;
            }
            if (node is ColumnExpression)
            {
                return node;
            }
            if (node is SqlExpression sqlNode && !_knownTypes.Contains(sqlNode.GetType().Assembly) && _printer.PrintExpression(sqlNode, "merge_action()".Length) == "merge_action()")
            {
                _hasMergeActions = true;

                return node;
            }

            return base.VisitExtension(node);
        }
    }
}