using EFCore.ReturningExtensions.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure.Internal;
using Pomelo.EntityFrameworkCore.MySql.Query.Internal;
using System.Linq.Expressions;
using System.Reflection;

namespace EFCore.ReturningExtensions.MySql.Query;

internal class MySqlReturningRelationalParameterBasedSqlProcessorFactory(
    RelationalParameterBasedSqlProcessorDependencies dependencies,
    IMySqlOptions options)
    : IRelationalParameterBasedSqlProcessorFactory
{
    public virtual RelationalParameterBasedSqlProcessor Create(bool useRelationalNulls)
        => new MySqlReturningRelationalParameterBasedSqlProcessor(dependencies, useRelationalNulls, options);
}

public class MySqlReturningRelationalParameterBasedSqlProcessor(
    RelationalParameterBasedSqlProcessorDependencies dependencies,
    bool useRelationalNulls,
    IMySqlOptions options)
    : MySqlParameterBasedSqlProcessor(dependencies, useRelationalNulls, options)
{
    protected override Expression ProcessSqlNullability(
        Expression selectExpression,
        IReadOnlyDictionary<string, object?> parametersValues,
        out bool canCache)
    {
        return new MySqlReturningMySqlSqlNullabilityProcessor(Dependencies, UseRelationalNulls).Process(
            selectExpression, parametersValues, out canCache);
    }

    internal class MySqlReturningMySqlSqlNullabilityProcessor(
        RelationalParameterBasedSqlProcessorDependencies dependencies,
        bool useRelationalNulls)
        : MySqlSqlNullabilityProcessor(dependencies, useRelationalNulls)
    {
        public override Expression Process(Expression queryExpression, IReadOnlyDictionary<string, object?> parameterValues, out bool canCache)
        {
            if (queryExpression is ReturningUpdateExpression returningUpdate)
            {
                var projectionLessSelect = returningUpdate.UpdateExpression.SelectExpression.Update(
                    [],
                    returningUpdate.UpdateExpression.SelectExpression.Tables,
                    returningUpdate.UpdateExpression.SelectExpression.Predicate,
                    returningUpdate.UpdateExpression.SelectExpression.GroupBy,
                    returningUpdate.UpdateExpression.SelectExpression.Having,
                    returningUpdate.UpdateExpression.SelectExpression.Orderings,
                    returningUpdate.UpdateExpression.SelectExpression.Limit,
                    returningUpdate.UpdateExpression.SelectExpression.Offset
                ).Clone();

                var update = (UpdateExpression)base.Process(
                    returningUpdate.UpdateExpression.Update(projectionLessSelect, returningUpdate.UpdateExpression.ColumnValueSetters), 
                    parameterValues, 
                    out canCache);

                var f1 = typeof(SelectExpression).GetField("_projection", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                var f2 = typeof(SelectExpression).GetField("_clientProjections", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                var f3 = typeof(SelectExpression).GetField("_identifier", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;

                f1.SetValue(update.SelectExpression, f1.GetValue(returningUpdate.UpdateExpression.SelectExpression));
                f2.SetValue(update.SelectExpression, f2.GetValue(returningUpdate.UpdateExpression.SelectExpression));
                f3.SetValue(update.SelectExpression, f3.GetValue(returningUpdate.UpdateExpression.SelectExpression));

                return returningUpdate.Update(update, returningUpdate.Projections);
            }

            if (queryExpression is ReturningDeleteExpression returningDelete)
            {
                var projectionLessSelect = returningDelete.DeleteExpression.SelectExpression.Update(
                    [],
                    returningDelete.DeleteExpression.SelectExpression.Tables,
                    returningDelete.DeleteExpression.SelectExpression.Predicate,
                    returningDelete.DeleteExpression.SelectExpression.GroupBy,
                    returningDelete.DeleteExpression.SelectExpression.Having,
                    returningDelete.DeleteExpression.SelectExpression.Orderings,
                    returningDelete.DeleteExpression.SelectExpression.Limit,
                    returningDelete.DeleteExpression.SelectExpression.Offset
                ).Clone();

                var delete = (DeleteExpression)base.Process(
                    returningDelete.DeleteExpression.Update(projectionLessSelect), 
                    parameterValues, 
                    out canCache);

                var f1 = typeof(SelectExpression).GetField("_projection", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                var f2 = typeof(SelectExpression).GetField("_clientProjections", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                var f3 = typeof(SelectExpression).GetField("_identifier", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;

                f1.SetValue(delete.SelectExpression, f1.GetValue(returningDelete.DeleteExpression.SelectExpression));
                f2.SetValue(delete.SelectExpression, f2.GetValue(returningDelete.DeleteExpression.SelectExpression));
                f3.SetValue(delete.SelectExpression, f3.GetValue(returningDelete.DeleteExpression.SelectExpression));

                return returningDelete.Update(delete, returningDelete.Projections);
            }

            if (queryExpression is ReturningMergeExpression returningMerge)
            {
                var projectionLessSelect = returningMerge.SelectExpression.Update(
                    [],
                    returningMerge.SelectExpression.Tables,
                    returningMerge.SelectExpression.Predicate,
                    returningMerge.SelectExpression.GroupBy,
                    returningMerge.SelectExpression.Having,
                    returningMerge.SelectExpression.Orderings,
                    returningMerge.SelectExpression.Limit,
                    returningMerge.SelectExpression.Offset
                ).Clone();

                var select = (SelectExpression)base.Process(
                    projectionLessSelect,
                    parameterValues,
                    out canCache);

                var f1 = typeof(SelectExpression).GetField("_projection", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                var f2 = typeof(SelectExpression).GetField("_clientProjections", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
                var f3 = typeof(SelectExpression).GetField("_identifier", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;

                f1.SetValue(select, f1.GetValue(returningMerge.SelectExpression));
                f2.SetValue(select, f2.GetValue(returningMerge.SelectExpression));
                f3.SetValue(select, f3.GetValue(returningMerge.SelectExpression));

                return returningMerge.Update(select);
            }

            return base.Process(queryExpression, parameterValues, out canCache);
        }
    }
}