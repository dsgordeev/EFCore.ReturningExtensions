using System.Collections.ObjectModel;
using System.Linq.Expressions;

namespace EFCore.ReturningExtensions.Expressions
{
    public static class ExpressionVisitorExtensions
    {
        public static IReadOnlyList<T> VisitAndConvert2<T>(this ExpressionVisitor visitor, IReadOnlyList<T> nodes, string? callerName = null) where T : Expression
        {
            ArgumentNullException.ThrowIfNull(nodes);
            T[]? newNodes = null;
            for (int i = 0, n = nodes.Count; i < n; i++)
            {
                T? node = visitor.Visit(nodes[i]) as T;
                if (node == null)
                {
                    throw new InvalidOperationException($"MustRewriteToSameNode, {callerName}, {typeof(T)}, {callerName}");
                }

                if (newNodes != null)
                {
                    newNodes[i] = node;
                }
                else if (!object.ReferenceEquals(node, nodes[i]))
                {
                    newNodes = new T[n];
                    for (int j = 0; j < i; j++)
                    {
                        newNodes[j] = nodes[j];
                    }
                    newNodes[i] = node;
                }
            }
            if (newNodes == null)
            {
                return nodes;
            }
            return new TrueReadOnlyCollection<T>(newNodes);
        }

    }
}

internal sealed class TrueReadOnlyCollection<T> : ReadOnlyCollection<T>
{
    /// <summary>
    /// Creates instance of TrueReadOnlyCollection, wrapping passed in array.
    /// !!! DOES NOT COPY THE ARRAY !!!
    /// </summary>
    public TrueReadOnlyCollection(params T[] list)
        : base(list)
    {
    }
}
