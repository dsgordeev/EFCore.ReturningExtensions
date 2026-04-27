using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace EFCore.ReturningExtensions.Sqlite.Expressions;

internal class MergeSourceColumnExpression(ColumnExpression x)
    : ColumnExpression(x.Name, x.TableAlias, x.Type, x.TypeMapping, x.IsNullable);