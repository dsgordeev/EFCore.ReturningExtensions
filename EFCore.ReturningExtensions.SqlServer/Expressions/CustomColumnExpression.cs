using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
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
    public CustomColumnExpression(
        string name,
        TableExpressionBase table,
        Type nodeType,
        RelationalTypeMapping? typeMapping,
        bool isNullable)
        : this(name, ((CustomTableExpression)table).Alias!, nodeType, typeMapping, isNullable)
    {
        _table = table;
    }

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

    public override string Name { get; } = name;
    private TableExpressionBase _table = null!;
    public override TableExpressionBase Table => _table;
    public override string TableAlias { get; } = tableAlias;
    public override bool IsNullable { get; } = isNullable;

    public class CustomTableExpression : TableExpressionBase
    {
        public CustomTableExpression(string? alias) : base(alias)
        {
        }

        public CustomTableExpression(string? alias, IEnumerable<IAnnotation>? annotations) : base(alias, annotations)
        {
        }

        protected override void Print(ExpressionPrinter expressionPrinter)
        {
        }

        protected override TableExpressionBase CreateWithAnnotations(IEnumerable<IAnnotation> annotations)
        {
            return this;
        }
    }
}