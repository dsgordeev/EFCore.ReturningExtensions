using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace EFCore.ReturningExtensions.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class QueryableMaterializationAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "EFRETEXT001";

    private static readonly string[] TargetExtensionTypeNames =
    [
        "EFCore.ReturningExtensions.Extensions.ReturningUpdateExpressionExtensions",
        "EFCore.ReturningExtensions.Extensions.ReturningDeleteExpressionExtensions",
        "EFCore.ReturningExtensions.Extensions.ReturningMergeExpressionExtensions"
    ];

    // Query-hint methods: they preserve the IQueryable, so we can safely unwind
    // through them while walking up the chain.
    private static readonly ImmutableHashSet<string> HintMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "TagWith", "TagWithCallSite",
        "AsNoTracking", "AsNoTrackingWithIdentityResolution",
        "AsTracking");

    // Materialization methods: after these calls the receiver is an in-memory
    // collection (or a string), so any further operation is not against IQueryable.
    private static readonly ImmutableHashSet<string> MaterializationMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "ToList", "ToListAsync",
        "ToArray", "ToArrayAsync",
        "ToDictionary", "ToDictionaryAsync",
        "ToHashSet", "ToHashSetAsync",
        "AsEnumerable", "AsAsyncEnumerable",
        "ToQueryString");

    private static readonly ImmutableHashSet<string> AllowedChainedMethods =
        HintMethods.Union(MaterializationMethods);

    // Only methods declared in these containers are considered "known queryable
    // terminal/scalar methods". Anything else (user extensions) is treated as valid.
    private static readonly ImmutableHashSet<string> KnownQueryableMethodContainers = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "System.Linq.Queryable",
        "System.Linq.Enumerable",
        "System.Linq.AsyncEnumerable",
        "Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions",
        "Microsoft.EntityFrameworkCore.RelationalQueryableExtensions");

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Использован недопустимый метод материализации",
        messageFormat: "После вызова '{0}' поддерживается только материализация для перечисления ({1})",
        category: "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var targetExtensionTypes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);

            foreach (var typeName in TargetExtensionTypeNames)
            {
                var symbol = compilationContext.Compilation.GetTypeByMetadataName(typeName);
                if (symbol is not null)
                    targetExtensionTypes.Add(symbol);
            }

            if (targetExtensionTypes.Count == 0)
                return;

            compilationContext.RegisterOperationAction(operationContext =>
            {
                var outerInvocation = (IInvocationOperation)operationContext.Operation;
                var outerMethod = outerInvocation.TargetMethod;

                // 1. System.Object methods (ToString, GetType, Equals, GetHashCode) are fine.
                if (outerMethod.ContainingType?.SpecialType == SpecialType.System_Object)
                    return;

                // 2. Whitelisted materializers, query hints and ToQueryString are fine.
                if (AllowedChainedMethods.Contains(outerMethod.Name))
                    return;

                // 3. Only known LINQ/EF methods can be violations.
                //    Custom user methods are allowed.
                if (!IsKnownQueryableMethod(outerMethod))
                    return;

                // 4. Receiver (instance for instance methods, arg[0] for extensions).
                var receiver = GetReceiver(outerInvocation);
                if (receiver is null)
                    return;

                receiver = UnwrapImplicitConversions(receiver);

                // 5. Walk the receiver chain:
                //    - hint methods keep the chain queryable -> keep unwinding;
                //    - materialization methods terminate it -> stop, no violation.
                while (receiver is IInvocationOperation chainedInvocation)
                {
                    var chainedName = chainedInvocation.TargetMethod.Name;

                    if (MaterializationMethods.Contains(chainedName))
                        return; // Already materialized; scalar after this is fine.

                    if (!HintMethods.Contains(chainedName))
                        break; // Unknown intermediate call -> stop unwinding.

                    receiver = GetReceiver(chainedInvocation);
                    if (receiver is null)
                        return;

                    receiver = UnwrapImplicitConversions(receiver);
                }

                // 6. If the chain resolves to one of the target extensions -> report.
                if (receiver is IInvocationOperation innerInvocation &&
                    innerInvocation.TargetMethod.IsExtensionMethod &&
                    targetExtensionTypes.Contains(innerInvocation.TargetMethod.ContainingType))
                {
                    var allowedMethodsList = string.Join(", ", AllowedChainedMethods);

                    operationContext.ReportDiagnostic(Diagnostic.Create(
                        Rule,
                        outerInvocation.Syntax.GetLocation(),
                        innerInvocation.TargetMethod.Name,
                        allowedMethodsList));
                }
            }, OperationKind.Invocation);
        });
    }

    private static bool IsKnownQueryableMethod(IMethodSymbol method)
    {
        var containingType = method.ContainingType;
        if (containingType is null)
            return false;

        var ns = containingType.ContainingNamespace?.ToDisplayString();
        var fullName = string.IsNullOrEmpty(ns)
            ? containingType.Name
            : $"{ns}.{containingType.Name}";

        return KnownQueryableMethodContainers.Contains(fullName);
    }

    private static IOperation? GetReceiver(IInvocationOperation invocation)
    {
        if (invocation.Instance is not null)
            return invocation.Instance;
        if (invocation.TargetMethod.IsExtensionMethod && invocation.Arguments.Length > 0)
            return invocation.Arguments[0].Value;
        return null;
    }

    private static IOperation UnwrapImplicitConversions(IOperation operation)
    {
        while (operation is IConversionOperation conversion && conversion.IsImplicit)
            operation = conversion.Operand;
        return operation;
    }
}