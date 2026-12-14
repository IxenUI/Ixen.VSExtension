using Ixen.Core.Language.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;

namespace Ixen.VSExtension.Completion.Xnl
{
    internal static class RoslynXnlBindings
    {
        private const string SHADOW_CLASS = "__IxenXnlCompletion";
        private const string MODEL_PARAMETER = "model";

        private static readonly string[] KEYWORDS = { "false", "new", "null", "true" };

        private sealed class Shadow
        {
            internal string Source;
            internal SyntaxTree Tree;
            internal SemanticModel Semantic;
            internal int WordStart;
            internal INamedTypeSymbol Model;
        }

        internal static ISymbol SymbolAt(RoslynXnlCatalog catalog, string viewName, XnlCompletionContext located)
        {
            Shadow shadow = Build(catalog, viewName, located, true);
            SyntaxToken token = shadow.Tree.GetRoot().FindToken(shadow.WordStart);

            if (!token.IsKind(SyntaxKind.IdentifierToken) || token.Parent == null)
            {
                return null;
            }

            SymbolInfo info = shadow.Semantic.GetSymbolInfo(token.Parent);

            return info.Symbol ?? info.CandidateSymbols.FirstOrDefault();
        }

        internal static IReadOnlyList<IMethodSymbol> MethodsOf(RoslynXnlCatalog catalog, string viewName,
            XnlCompletionContext located, XnlCall call)
        {
            var target = new XnlCompletionContext(XnlCompletionKind.Binding, located.TypeName, located.PropertyName,
                0, call.Name.Length, null, located.Expression.Substring(0, call.NameEnd), located.TwoWay, located.Scopes);
            Shadow shadow = Build(catalog, viewName, target, true);
            SyntaxToken token = shadow.Tree.GetRoot().FindToken(shadow.WordStart);

            if (!token.IsKind(SyntaxKind.IdentifierToken) || token.Parent == null)
            {
                return new IMethodSymbol[0];
            }

            SyntaxNode node = token.Parent;

            if (node.Parent is MemberAccessExpressionSyntax access && access.Name == node)
            {
                node = access;
            }

            return shadow.Semantic.GetMemberGroup(node).OfType<IMethodSymbol>().ToArray();
        }

        internal static IReadOnlyList<string> Complete(RoslynXnlCatalog catalog, string viewName, XnlCompletionContext located)
        {
            Shadow shadow = Build(catalog, viewName, located, false);
            string source = shadow.Source;
            SemanticModel semantic = shadow.Semantic;
            int wordStart = shadow.WordStart;
            INamedTypeSymbol model = shadow.Model;

            int dot = wordStart - 1;

            while (dot >= 0 && char.IsWhiteSpace(source[dot]))
            {
                dot--;
            }

            IEnumerable<ISymbol> symbols = dot >= 0 && source[dot] == '.'
                ? MembersAfter(semantic, shadow.Tree.GetRoot().FindToken(dot), wordStart)
                : InScope(semantic, wordStart, model);

            IEnumerable<string> names = symbols
                .Where(s => s.CanBeReferencedByName && s.Name != SHADOW_CLASS)
                .Select(s => s.Name);

            if (dot < 0 || source[dot] != '.')
            {
                names = names.Concat(KEYWORDS);
            }

            return names.Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }

        private static Shadow Build(RoslynXnlCatalog catalog, string viewName, XnlCompletionContext located, bool qualifyWord)
        {
            Compilation compilation = catalog.Compilation;
            INamedTypeSymbol model = catalog.ModelOf(viewName);
            ITypeSymbol args = located.TwoWay ? null : catalog.EventArgsOf(located.TypeName, located.PropertyName);
            Func<string, string> qualifier = Qualifier(model);

            string typed = located.Expression.Substring(located.Expression.Length - located.SpanLength);
            string before = located.Expression.Substring(0, located.Expression.Length - located.SpanLength);

            var sb = new StringBuilder();

            sb.Append("using Ixen.Core;\nusing Ixen.Core.Visual;\nnamespace Ixen.Views\n{\ninternal static class ")
                .Append(SHADOW_CLASS)
                .Append("\n{\ninternal static void Complete(")
                .Append(model != null ? Global(model) : "object")
                .Append(' ')
                .Append(MODEL_PARAMETER);

            if (args != null)
            {
                sb.Append(", object sender, ").Append(Global(args)).Append(" e");
            }

            sb.Append(")\n{\n");

            int blocks = 0;

            foreach (string line in located.Scopes)
            {
                sb.Append(XnlExpressions.Qualify(line, qualifier)).Append('\n');

                if (line.EndsWith(XnlScopes.BLOCK, StringComparison.Ordinal))
                {
                    blocks++;
                }
            }

            sb.Append("_ = ").Append(qualifyWord
                ? XnlExpressions.Qualify(before + typed, qualifier)
                : XnlExpressions.Qualify(before, qualifier) + typed);

            int wordStart = sb.Length - typed.Length;

            sb.Append(";\n").Append('}', blocks + 3).Append('\n');

            string source = sb.ToString();
            var options = compilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions ?? CSharpParseOptions.Default;
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, options);
            SemanticModel semantic = compilation.AddSyntaxTrees(tree).GetSemanticModel(tree);

            return new Shadow { Source = source, Tree = tree, Semantic = semantic, WordStart = wordStart, Model = model };
        }

        internal static Func<string, string> Qualifier(INamedTypeSymbol model)
        {
            if (model == null)
            {
                return _ => null;
            }

            var instance = new HashSet<string>(StringComparer.Ordinal);
            var statics = new HashSet<string>(StringComparer.Ordinal);

            for (INamedTypeSymbol current = model; current != null; current = current.BaseType)
            {
                foreach (ISymbol member in current.GetMembers())
                {
                    if (member.Kind == SymbolKind.Property || member.Kind == SymbolKind.Field || member.Kind == SymbolKind.Method)
                    {
                        (member.IsStatic ? statics : instance).Add(member.Name);
                    }
                }
            }

            string typeName = Global(model);

            return name => instance.Contains(name) ? MODEL_PARAMETER : statics.Contains(name) ? typeName : null;
        }

        private static IEnumerable<ISymbol> MembersAfter(SemanticModel semantic, SyntaxToken dot, int position)
        {
            ExpressionSyntax receiver = null;
            bool conditional = false;

            if (dot.Parent is MemberAccessExpressionSyntax access)
            {
                receiver = access.Expression;
            }
            else if (dot.Parent is MemberBindingExpressionSyntax binding)
            {
                receiver = binding.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression;
                conditional = true;
            }

            if (receiver == null)
            {
                return Enumerable.Empty<ISymbol>();
            }

            SymbolInfo info = semantic.GetSymbolInfo(receiver);
            ISymbol symbol = info.Symbol ?? info.CandidateSymbols.FirstOrDefault();

            if (symbol is INamespaceSymbol space)
            {
                return semantic.LookupNamespacesAndTypes(position, space);
            }

            if (symbol is ITypeSymbol staticType)
            {
                return semantic.LookupSymbols(position, staticType).Where(s => s.IsStatic || s is ITypeSymbol);
            }

            ITypeSymbol type = semantic.GetTypeInfo(receiver).Type;

            if (type == null || type.TypeKind == TypeKind.Error)
            {
                return Enumerable.Empty<ISymbol>();
            }

            if (conditional && type is INamedTypeSymbol named
                && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                type = named.TypeArguments[0];
            }

            return semantic.LookupSymbols(position, type, includeReducedExtensionMethods: true)
                .Where(s => !s.IsStatic || (s is IMethodSymbol method && method.MethodKind == MethodKind.ReducedExtension));
        }

        private static IEnumerable<ISymbol> InScope(SemanticModel semantic, int position, INamedTypeSymbol model)
        {
            ImmutableArray<ISymbol> visible = semantic.LookupSymbols(position);
            IEnumerable<ISymbol> locals = visible.Where(s =>
                (s.Kind == SymbolKind.Local || s.Kind == SymbolKind.Parameter || s.Kind == SymbolKind.RangeVariable)
                && s.Name != MODEL_PARAMETER);
            IEnumerable<ISymbol> types = visible.Where(s => s.Kind == SymbolKind.Namespace || s.Kind == SymbolKind.NamedType);
            IEnumerable<ISymbol> members = model == null
                ? Enumerable.Empty<ISymbol>()
                : semantic.LookupSymbols(position, model).Where(s => s.Kind != SymbolKind.NamedType);

            return locals.Concat(members).Concat(types);
        }

        internal static string Global(ITypeSymbol type)
            => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }
}
