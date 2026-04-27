using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace EFCore.ReturningExtensions.SqlServer.Expressions;

internal class CustomColumnExpression(
    string name,
    string tableAlias,
    Type nodeType,
    RelationalTypeMapping? typeMapping,
    bool isNullable)
    : ColumnExpression(nodeType, typeMapping)
{
    protected override Expression VisitChildren(ExpressionVisitor visitor)
    {
        return this;
    }

    public override CustomColumnExpression MakeNullable() =>
        IsNullable
            ? this
            : new CustomColumnExpression(
                Name,
                TableAlias,
                Type,
                TypeMapping,
                true);

    public override SqlExpression ApplyTypeMapping(RelationalTypeMapping? typeMapping)
    {
        return new CustomColumnExpression(
            Name,
            TableAlias,
            Type,
            typeMapping,
            IsNullable);
    }

    public override string Name { get; } = name;
    public override TableExpressionBase Table { get; } = null!;
    public override string TableAlias { get; } = tableAlias;
    public override bool IsNullable { get; } = isNullable;
}