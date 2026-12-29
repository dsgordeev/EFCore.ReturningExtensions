using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EFCore.ReturningExtensions.Expressions;

public class UpsertSettersBuilder
{
    private readonly List<NewExpression> _setters = [];
    private LambdaExpression? _predicate;

    private static ConstructorInfo? _setterTupleConstructor;

    [EntityFrameworkInternal]
    public virtual NewArrayExpression BuildSettersExpression()
        => Expression.NewArrayInit(typeof(ITuple), _setters);

    [EntityFrameworkInternal]
    public virtual LambdaExpression? BuildPredicate() => _predicate;


    [EntityFrameworkInternal]
    protected virtual UpsertSettersBuilder SetProperty(LambdaExpression propertyExpression, LambdaExpression valueExpression)
    {
        _setters.Add(
            Expression.New(
                _setterTupleConstructor ??= typeof(Tuple<Delegate, object>).GetConstructor([typeof(Delegate), typeof(object)])!,
                propertyExpression,
                valueExpression));

        return this;
    }

    protected void InternalOn(LambdaExpression predicate)
    {
        _predicate = predicate;
    }

    public sealed class WhenMatch<TSource, TTarget> : UpsertSettersBuilder
    {
        [EntityFrameworkInternal]
        public WhenMatch()
        {
        }

        public UpdateBuilder SetProperty<TProperty>(
            Expression<Func<TTarget, TProperty>> propertyExpression,
            Expression<Func<TSource, TTarget, TProperty>> valueExpression)
        {
            SetProperty((LambdaExpression)propertyExpression, valueExpression);
            return new UpdateBuilder(this);
        }

        public DeleteBuilder Delete() => new(this);

        [method: EntityFrameworkInternal]
        public sealed class UpdateBuilder(WhenMatch<TSource, TTarget> chain) : UpsertSettersBuilder
        {
            public UpdateBuilder SetProperty<TProperty>(
                Expression<Func<TTarget, TProperty>> propertyExpression,
                Expression<Func<TSource, TTarget, TProperty>> valueExpression)
            {
                chain.SetProperty((LambdaExpression)propertyExpression, valueExpression);
                return this;
            }

            public WhenMatch<TSource, TTarget> On(Expression<Func<TSource, TTarget, bool>> updatePredicate)
            {
                chain.InternalOn(updatePredicate);

                return chain;
            }
        }

        [method: EntityFrameworkInternal]
        public sealed class DeleteBuilder(WhenMatch<TSource, TTarget> chain) : UpsertSettersBuilder
        {
            public WhenMatch<TSource, TTarget> On(Expression<Func<TSource, TTarget, bool>> updatePredicate)
            {
                chain.InternalOn(updatePredicate);

                return chain;
            }
        }
    }

    public sealed class WhenNotMatchByTarget<TSource, TTarget> : UpsertSettersBuilder
    {
        [EntityFrameworkInternal]
        public WhenNotMatchByTarget()
        {
        }

        public UpdateBuilder SetProperty<TProperty>(
            Expression<Func<TTarget, TProperty>> propertyExpression,
            Expression<Func<TSource, TProperty>> valueExpression)
        {
            SetProperty((LambdaExpression)propertyExpression, valueExpression);
            return new UpdateBuilder(this);
        }

        [method: EntityFrameworkInternal]
        public sealed class UpdateBuilder(WhenNotMatchByTarget<TSource, TTarget> chain) : UpsertSettersBuilder
        {
            public UpdateBuilder SetProperty<TProperty>(
                Expression<Func<TTarget, TProperty>> propertyExpression,
                Expression<Func<TSource, TProperty>> valueExpression)
            {
                chain.SetProperty(propertyExpression, valueExpression);
                return this;
            }

            public WhenNotMatchByTarget<TSource, TTarget> On(Expression<Func<TSource, bool>> updatePredicate)
            {
                chain.InternalOn(updatePredicate);

                return chain;
            }
        }
    }

    public sealed class WhenNotMatchBySource<TSource> : UpsertSettersBuilder
    {
        [EntityFrameworkInternal]
        public WhenNotMatchBySource()
        {
        }

        public UpdateBuilder SetProperty<TProperty>(
            Expression<Func<TSource, TProperty>> propertyExpression,
            Expression<Func<TSource, TProperty>> valueExpression)
        {
            SetProperty((LambdaExpression)propertyExpression, valueExpression);
            return new UpdateBuilder(this);
        }

        public DeleteBuilder Delete() => new(this);

        [method: EntityFrameworkInternal]
        public sealed class UpdateBuilder(WhenNotMatchBySource<TSource> chain) : UpsertSettersBuilder
        {
            public UpdateBuilder SetProperty<TProperty>(
                Expression<Func<TSource, TProperty>> propertyExpression,
                Expression<Func<TSource, TProperty>> valueExpression)
            {
                chain.SetProperty((LambdaExpression)propertyExpression, valueExpression);
                return this;
            }

            public WhenNotMatchBySource<TSource> On(Expression<Func<TSource, bool>> updatePredicate)
            {
                chain.InternalOn(updatePredicate);

                return chain;
            }
        }

        [method: EntityFrameworkInternal]
        public sealed class DeleteBuilder(WhenNotMatchBySource<TSource> chain) : UpsertSettersBuilder
        {
            public WhenNotMatchBySource<TSource> On(Expression<Func<TSource, bool>> updatePredicate)
            {
                chain.InternalOn(updatePredicate);

                return chain;
            }
        }
    }
}