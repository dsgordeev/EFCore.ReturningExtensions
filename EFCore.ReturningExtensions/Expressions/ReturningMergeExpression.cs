using System.Diagnostics;
using System.Linq.Expressions;
using EFCore.ReturningExtensions.NonQueryPatch.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace EFCore.ReturningExtensions.Expressions;

[DebuggerDisplay("{Microsoft.EntityFrameworkCore.Query.ExpressionPrinter.Print(this), nq}")]
public class ReturningMergeExpression(
    TableExpression table,
    SelectExpression selectExpression,
    ValuesExpression? valuesExpression,
    Expression? tableValuesExpression,
    Expression matchPredicate,
    IReadOnlyList<ColumnValueSetter> updateColumnValueSetters,
    Expression? updatePredicate,
    IReadOnlyList<ColumnValueSetter> insertColumnValueSetters,
    Expression? insertPredicate,
    IReadOnlyList<ColumnValueSetter> deleteColumnValueSetters,
    Expression? deletePredicate,
    IReadOnlyList<ProjectionExpression> projections,
    Type type)
    : Expression, IPrintableExpression
{
    public override Type Type => type;

    public override ExpressionType NodeType => ExpressionType.Extension;

    public TableExpression Table { get; } = table;
    public SelectExpression SelectExpression { get; } = selectExpression;
    public ValuesExpression? ValuesExpression { get; } = valuesExpression;
    public Expression? TableValuesExpression { get; } = tableValuesExpression;
    public Expression MatchPredicate { get; } = matchPredicate;
    public IReadOnlyList<ColumnValueSetter> UpdateColumnValueSetters { get; } = updateColumnValueSetters;
    public Expression? UpdatePredicate { get; } = updatePredicate;
    public IReadOnlyList<ColumnValueSetter> InsertColumnValueSetters { get; } = insertColumnValueSetters;
    public Expression? InsertPredicate { get; } = insertPredicate;
    public IReadOnlyList<ColumnValueSetter> DeleteColumnValueSetters { get; } = deleteColumnValueSetters;
    public Expression? DeletePredicate { get; } = deletePredicate;

    public IReadOnlyList<ProjectionExpression> Projections { get; } = projections;
    
    public void Print(ExpressionPrinter expressionPrinter)
    {
        expressionPrinter.Append("MERGE ");
        expressionPrinter.Visit(Table);
        expressionPrinter.AppendLine("USING ( ");
        if (TableValuesExpression != null)
        {
            expressionPrinter.Visit(TableValuesExpression);
        }
        if (ValuesExpression != null)
        {
            expressionPrinter.Visit(ValuesExpression);
        }
        expressionPrinter.AppendLine(") ON ");
        expressionPrinter.Visit(MatchPredicate);

        if (UpdateColumnValueSetters.Count > 0)
        {
            expressionPrinter.AppendLine("WHEN MATCH ");
            if (UpdatePredicate != null!)
            {
                expressionPrinter.Visit(UpdatePredicate);
            }
            expressionPrinter.AppendLine("UPDATE SET");
            expressionPrinter.Visit(UpdateColumnValueSetters[0].Column);
            expressionPrinter.AppendLine(" = ");
            expressionPrinter.Visit(UpdateColumnValueSetters[0].Value);
            foreach (var x in UpdateColumnValueSetters.Skip(1))
            {
                expressionPrinter.AppendLine(",");
                expressionPrinter.Visit(x.Column);
                expressionPrinter.AppendLine(" = ");
                expressionPrinter.Visit(x.Value);
            }
        }

        if (InsertColumnValueSetters.Count > 0)
        {
            expressionPrinter.AppendLine("WHEN NOT MATCH ");
            if (InsertPredicate != null!)
            {
                expressionPrinter.Visit(InsertPredicate);
            }
            expressionPrinter.AppendLine("INSERT ");
            expressionPrinter.Visit(InsertColumnValueSetters[0].Column);
            expressionPrinter.AppendLine(" = ");
            expressionPrinter.Visit(InsertColumnValueSetters[0].Value);
            foreach (var x in InsertColumnValueSetters.Skip(1))
            {
                expressionPrinter.AppendLine(",");
                expressionPrinter.Visit(x.Column);
                expressionPrinter.AppendLine(" = ");
                expressionPrinter.Visit(x.Value);
            }
        }

        if (DeleteColumnValueSetters.Count > 0)
        {
            expressionPrinter.AppendLine("WHEN MATCH BY SOURCE");
            if (DeletePredicate != null!)
            {
                expressionPrinter.Visit(DeletePredicate);
            }
            expressionPrinter.AppendLine("UPDATE SET");
            expressionPrinter.Visit(DeleteColumnValueSetters[0].Column);
            expressionPrinter.AppendLine(" = ");
            expressionPrinter.Visit(DeleteColumnValueSetters[0].Value);
            foreach (var x in DeleteColumnValueSetters.Skip(1))
            {
                expressionPrinter.AppendLine(",");
                expressionPrinter.Visit(x.Column);
                expressionPrinter.AppendLine(" = ");
                expressionPrinter.Visit(x.Value);
            }
        }

        expressionPrinter.Append("WITH RETURNING ");
        if (Projections.Count > 0)
        {
            expressionPrinter.Visit(Projections[0]);
            foreach (var projection in Projections.Skip(1))
            {
                expressionPrinter.AppendLine(",");
                expressionPrinter.Visit(projection);
            }
        }
    }

    protected override Expression VisitChildren(ExpressionVisitor visitor) => this;

    public ReturningMergeExpression Update(
        TableExpression newTable,
        SelectExpression newSelectExpression,
        ValuesExpression? newValuesExpression,
        ShapedQueryExpression? newTableValuesExpression,
        Expression newMatchPredicate,
        IReadOnlyList<ColumnValueSetter> newUpdateColumnValueSetters,
        Expression? newUpdatePredicate,
        IReadOnlyList<ColumnValueSetter> newInsertColumnValueSetters,
        Expression? newInsertPredicate,
        IReadOnlyList<ColumnValueSetter> newDeleteColumnValueSetters,
        Expression? newDeletePredicate,
        IReadOnlyList<ProjectionExpression> newProjections)
        => !Table.Equals(newTable) ||
           !SelectExpression.Equals(newSelectExpression) ||
           !((ValuesExpression == null && newValuesExpression == null) || (ValuesExpression != null && !ValuesExpression.Equals(newValuesExpression))) ||
           !((TableValuesExpression == null && newTableValuesExpression == null) || (TableValuesExpression != null && !TableValuesExpression.Equals(newTableValuesExpression))) ||
           !MatchPredicate.Equals(newMatchPredicate) ||
           !UpdateColumnValueSetters.SequenceEqual(newUpdateColumnValueSetters) ||
           !((UpdatePredicate == null && newUpdatePredicate == null) || (UpdatePredicate != null && UpdatePredicate.Equals(newUpdatePredicate))) ||
           !InsertColumnValueSetters.SequenceEqual(newInsertColumnValueSetters) ||
           !((InsertPredicate == null && newInsertPredicate == null) || (InsertPredicate != null && InsertPredicate.Equals(newInsertPredicate))) ||
           !DeleteColumnValueSetters.SequenceEqual(newDeleteColumnValueSetters) ||
           !((DeletePredicate == null && newDeletePredicate == null) || (DeletePredicate != null && DeletePredicate.Equals(newDeletePredicate))) ||
           !Projections.SequenceEqual(newProjections)
            ? new ReturningMergeExpression(
                newTable,
                newSelectExpression,
                newValuesExpression,
                newTableValuesExpression,
                newMatchPredicate,
                newUpdateColumnValueSetters,
                newUpdatePredicate,
                newInsertColumnValueSetters,
                newInsertPredicate,
                newDeleteColumnValueSetters,
                newDeletePredicate,
                newProjections,
                Type)
            : this;

    public ReturningMergeExpression Update(SelectExpression newSelectExpression)
        => !SelectExpression.Equals(newSelectExpression)
            ? new ReturningMergeExpression(
                Table,
                newSelectExpression,
                ValuesExpression,
                TableValuesExpression,
                MatchPredicate,
                UpdateColumnValueSetters,
                UpdatePredicate,
                InsertColumnValueSetters,
                InsertPredicate,
                DeleteColumnValueSetters,
                DeletePredicate,
                Projections,
                Type)
            : this;

    public override bool Equals(object? obj)
        => obj != null
           && (ReferenceEquals(this, obj)
               || obj is ReturningMergeExpression expression
               && Equals(expression));

    private bool Equals(ReturningMergeExpression expression)
        => Table.Equals(expression.Table)
           && SelectExpression.Equals(expression.SelectExpression)
           && ((ValuesExpression == null && expression.ValuesExpression == null) || (ValuesExpression != null && !ValuesExpression.Equals(expression.ValuesExpression)))
           && ((TableValuesExpression == null && expression.TableValuesExpression == null) || (TableValuesExpression != null && !TableValuesExpression.Equals(expression.TableValuesExpression)))
           && MatchPredicate.Equals(expression.MatchPredicate)
           && UpdateColumnValueSetters.SequenceEqual(expression.UpdateColumnValueSetters)
           && ((UpdatePredicate == null && expression.UpdatePredicate == null) || (UpdatePredicate != null && UpdatePredicate.Equals(expression.UpdatePredicate)))
           && InsertColumnValueSetters.SequenceEqual(expression.InsertColumnValueSetters)
           && ((InsertPredicate == null && expression.InsertPredicate == null) || (InsertPredicate != null && InsertPredicate.Equals(expression.InsertPredicate)))
           && DeleteColumnValueSetters.SequenceEqual(expression.DeleteColumnValueSetters)
           && ((DeletePredicate == null && expression.DeletePredicate == null) || (DeletePredicate != null && DeletePredicate.Equals(expression.DeletePredicate)))
           && Projections.SequenceEqual(expression.Projections);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Table);
        hash.Add(SelectExpression);

        if (ValuesExpression != null)
        {
            hash.Add(ValuesExpression);
        }
        else
        {
            hash.Add(17);
        }

        if (TableValuesExpression != null)
        {
            hash.Add(TableValuesExpression);
        }
        else
        {
            hash.Add(23);
        }

        hash.Add(MatchPredicate);

        foreach (var item in UpdateColumnValueSetters)
        {
            hash.Add(item);
        }

        hash.Add(UpdatePredicate);

        foreach (var item in InsertColumnValueSetters)
        {
            hash.Add(item);
        }

        hash.Add(InsertPredicate);

        foreach (var item in DeleteColumnValueSetters)
        {
            hash.Add(item);
        }

        hash.Add(DeletePredicate);

        foreach (var item in Projections)
        {
            hash.Add(item);
        }

        return hash.ToHashCode();
    }
}