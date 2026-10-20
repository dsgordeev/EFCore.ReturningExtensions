using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EFCore.ReturningExtensions.Expressions;

public sealed record ExecuteUpdateSetter(LambdaExpression PropertySelector, Expression ValueExpression);

public class UpdateSettersBuilder
{
    private readonly List<NewExpression> _setters = [];

    private static ConstructorInfo? _setterTupleConstructor;

    [EntityFrameworkInternal]
    public virtual NewArrayExpression BuildSettersExpression()
        => Expression.NewArrayInit(typeof(ITuple), _setters);

    [EntityFrameworkInternal]
    public virtual UpdateSettersBuilder SetProperty(LambdaExpression propertyExpression, LambdaExpression valueExpression)
    {
        _setters.Add(
            Expression.New(
                _setterTupleConstructor ??= typeof(Tuple<Delegate, object>).GetConstructor([typeof(Delegate), typeof(object)])!,
                propertyExpression,
                valueExpression));

        return this;
    }

    [EntityFrameworkInternal]
    public virtual UpdateSettersBuilder SetProperty(LambdaExpression propertyExpression, Expression valueExpression)
    {
        if (valueExpression.Type.IsValueType)
        {
            valueExpression = Expression.Convert(valueExpression, typeof(object));
        }

        _setters.Add(
            Expression.New(
                _setterTupleConstructor ??= typeof(Tuple<Delegate, object>).GetConstructor([typeof(Delegate), typeof(object)])!,
                propertyExpression,
                valueExpression));

        return this;
    }
}

public sealed class UpdateSettersBuilder<TSource> : UpdateSettersBuilder
{
    [EntityFrameworkInternal]
    public UpdateSettersBuilder()
    {
    }

    public UpdateSettersBuilder<TSource> SetProperty<TProperty>(
        Expression<Func<TSource, TProperty>> propertyExpression,
        Expression<Func<TSource, TProperty>> valueExpression)
    {
        SetProperty((LambdaExpression)propertyExpression, valueExpression);
        return this;
    }

    public UpdateSettersBuilder<TSource> SetProperty<TProperty>(
        Expression<Func<TSource, TProperty>> propertyExpression,
        TProperty valueExpression)
    {
        SetProperty(propertyExpression, Expression.Constant(valueExpression, typeof(TProperty)));
        return this;
    }
}