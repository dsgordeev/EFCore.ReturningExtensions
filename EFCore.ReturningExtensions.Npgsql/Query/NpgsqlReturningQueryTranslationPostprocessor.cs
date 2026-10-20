using System.Diagnostics;
using System.Linq.Expressions;
using EFCore.ReturningExtensions.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Npgsql.EntityFrameworkCore.PostgreSQL.Query.Internal;

namespace EFCore.ReturningExtensions.Npgsql.Query;

internal class NpgsqlReturningQueryTranslationPostprocessorFactory(
    QueryTranslationPostprocessorDependencies dependencies,
    RelationalQueryTranslationPostprocessorDependencies relationalDependencies)
    : IQueryTranslationPostprocessorFactory
{
    [DebuggerStepThrough]
    public virtual QueryTranslationPostprocessor Create(QueryCompilationContext queryCompilationContext)
        => new NpgsqlReturningQueryTranslationPostprocessor(
            dependencies, relationalDependencies, (NpgsqlQueryCompilationContext)queryCompilationContext);
}

public class NpgsqlReturningQueryTranslationPostprocessor(
    QueryTranslationPostprocessorDependencies dependencies,
    RelationalQueryTranslationPostprocessorDependencies relationalDependencies,
    NpgsqlQueryCompilationContext queryCompilationContext)
    : NpgsqlQueryTranslationPostprocessor(dependencies, relationalDependencies, queryCompilationContext)
{
    public override Expression Process(Expression query)
    {
        if (query is ShapedQueryExpression shaped)
        {
            if (shaped.QueryExpression is ReturningUpdateExpression returningUpdate)
            {
                var select = (SelectExpression)base.Process(returningUpdate.UpdateExpression.SelectExpression);

                var update = returningUpdate.UpdateExpression.Update(select, returningUpdate.UpdateExpression.ColumnValueSetters);

                return shaped.UpdateQueryExpression(returningUpdate.Update(update, returningUpdate.Projections));
            }

            if (shaped.QueryExpression is ReturningDeleteExpression returningDelete)
            {
                var select = (SelectExpression)base.Process(returningDelete.DeleteExpression.SelectExpression);

                var delete = returningDelete.DeleteExpression.Update(returningDelete.DeleteExpression.Table, select);

                return shaped.UpdateQueryExpression(returningDelete.Update(delete, returningDelete.Projections));
            }

            if (shaped.QueryExpression is ReturningMergeExpression returningMerge)
            {
                var select = (SelectExpression)base.Process(returningMerge.SelectExpression);

                var delete = returningMerge.Update(select);

                return shaped.UpdateQueryExpression(delete);
            }
        }

        return base.Process(query);
    }
}