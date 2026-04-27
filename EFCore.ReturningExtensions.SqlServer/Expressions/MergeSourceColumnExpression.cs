using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace EFCore.ReturningExtensions.SqlServer.Expressions;

internal class MergeSourceColumnExpression : ColumnExpression
{
    private readonly ColumnExpression _columnExpression;

    public MergeSourceColumnExpression(ColumnExpression columnExpression) : base(
        columnExpression.Type,
        columnExpression.TypeMapping)
    {
        _columnExpression = columnExpression;

        Name = _columnExpression.Name;
        Table = _columnExpression.Table;
        TableAlias = _columnExpression.TableAlias;
        IsNullable = _columnExpression.IsNullable;
    }

    protected override Expression VisitChildren(ExpressionVisitor visitor)
    {
        return this;
    }

    public override MergeSourceColumnExpression MakeNullable() =>
        IsNullable
            ? this
            : new MergeSourceColumnExpression(_columnExpression.MakeNullable());

    public override SqlExpression ApplyTypeMapping(RelationalTypeMapping? typeMapping)
    {
        return new MergeSourceColumnExpression((ColumnExpression)_columnExpression.ApplyTypeMapping(typeMapping));
    }

    public override string Name { get; }
    public override TableExpressionBase Table { get; }
    public override string TableAlias { get; }
    public override bool IsNullable { get; }
}