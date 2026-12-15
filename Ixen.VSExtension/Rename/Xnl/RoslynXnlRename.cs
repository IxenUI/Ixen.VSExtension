using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Rename;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Ixen.VSExtension.Rename.Xnl
{
    internal static class RoslynXnlRename
    {
        internal const string VIEW_EXTENSION = ".xnl";
        internal const string SHEET_EXTENSION = ".xns";

        private const string GENERATED_SUFFIX = ".g.cs";

        private static readonly Regex CLASS_NAME = new Regex("^[A-Za-z_][A-Za-z0-9_-]*$");
        private static readonly Regex ELEMENT_NAME = new Regex("^[A-Za-z_][A-Za-z0-9_]*$");

        internal static XnlRenameTarget InView(RoslynXnlCatalog catalog, string viewName, string content, XnlLocation location)
        {
            switch (location.Kind)
            {
                case XnlLocationKind.ClassName:
                    return new XnlRenameTarget(location.Name, $"class '{location.Name}'", null, location, -1);

                case XnlLocationKind.ElementName:
                    return new XnlRenameTarget(location.Name, $"element '{location.Name}'", null, location, -1);

                case XnlLocationKind.ElementType:
                case XnlLocationKind.Binding:
                    return OfSymbol(catalog == null ? null : RoslynXnlSymbols.At(catalog, viewName, location), content, location);

                default:
                    return new XnlRenameTarget("Place the caret on a member, a variable, a type, a class or an element name to rename it.");
            }
        }

        internal static XnlRenameTarget InSheet(RoslynXnlCatalog catalog, XnlLocation selector)
        {
            switch (selector.Kind)
            {
                case XnlLocationKind.ClassName:
                    return new XnlRenameTarget(selector.Name, $"class '{selector.Name}'", null, selector, -1);

                case XnlLocationKind.ElementName:
                    return new XnlRenameTarget(selector.Name, $"element '{selector.Name}'", null, selector, -1);

                case XnlLocationKind.ElementType:
                    return OfSymbol(catalog?.TypeOf(selector.Name), null, selector);

                default:
                    return new XnlRenameTarget("Place the caret on a class, an element name or a type in a selector to rename it.");
            }
        }

        internal static bool IsValid(XnlRenameTarget target, string name)
            => !string.IsNullOrEmpty(name)
                && (target.Selector != null && target.Symbol == null
                    ? (target.Selector.Kind == XnlLocationKind.ClassName ? CLASS_NAME : ELEMENT_NAME).IsMatch(name)
                    : SyntaxFacts.IsValidIdentifier(name));

        internal static async Task<Solution> ApplyAsync(Solution solution, TextDocument origin, XnlRenameTarget target,
            string newName, Func<Project, CancellationToken, Task<RoslynXnlCatalog>> catalogOf, CancellationToken token)
        {
            if (target.IsLocal)
            {
                return await LocalAsync(solution, origin, target, newName, catalogOf, token).ConfigureAwait(false);
            }

            if (target.Symbol == null)
            {
                return await StylesAsync(solution, solution, target.Selector, newName, token).ConfigureAwait(false);
            }

            ISymbol real = await RealAsync(solution, target.Symbol, token).ConfigureAwait(false);

            if (real == null)
            {
                return null;
            }

            Solution renamed = await Renamer.RenameSymbolAsync(solution, real, newName, solution.Options, token)
                .ConfigureAwait(false);

            string key = KeyOf(target.Symbol);

            foreach (TextDocument view in Documents(solution, VIEW_EXTENSION))
            {
                string content = (await view.GetTextAsync(token).ConfigureAwait(false)).ToString();

                if (content.IndexOf(target.Name, StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                RoslynXnlCatalog catalog = await catalogOf(view.Project, token).ConfigureAwait(false);

                if (catalog == null)
                {
                    continue;
                }

                string viewName = Path.GetFileNameWithoutExtension(view.FilePath);
                var spans = new List<int>(Occurrences(content, target.Name,
                    location => KeyOf(RoslynXnlSymbols.At(catalog, viewName, location)) == key));

                if (target.Symbol is INamedTypeSymbol)
                {
                    spans.AddRange(XnlUsages.In(content, Selector(XnlLocationKind.ElementType, target.Name)).Select(u => u.SpanStart));
                }

                renamed = Replace(renamed, view, content, spans, target.Name.Length, newName);
            }

            if (target.Symbol is INamedTypeSymbol)
            {
                renamed = await StylesAsync(solution, renamed, Selector(XnlLocationKind.ElementType, target.Name), newName, token,
                    sheetsOnly: true).ConfigureAwait(false);
            }

            return renamed;
        }

        internal static IEnumerable<int> Occurrences(string content, string name, Func<XnlLocation, bool> matches)
        {
            var word = new Regex("(?<![\\w@])" + Regex.Escape(name) + "(?!\\w)");

            foreach (Match match in word.Matches(content))
            {
                XnlLocation location = XnlLocations.At(content, match.Index);

                if (location.Kind == XnlLocationKind.Binding && location.SpanStart == match.Index
                    && location.SpanLength == name.Length && matches(location))
                {
                    yield return match.Index;
                }
            }
        }

        private static XnlRenameTarget OfSymbol(ISymbol symbol, string content, XnlLocation location)
        {
            if (symbol == null)
            {
                return new XnlRenameTarget($"'{location.Name}' does not resolve to anything that can be renamed.");
            }

            if (symbol is ILocalSymbol || symbol is IRangeVariableSymbol)
            {
                int declaration = content == null ? -1 : XnlLocations.DeclarationOf(content, symbol.Name, location.SpanStart);

                return declaration < 0
                    ? new XnlRenameTarget($"'{symbol.Name}' is declared where it cannot be renamed.")
                    : new XnlRenameTarget(symbol.Name, $"variable '{symbol.Name}'", symbol, null, declaration);
            }

            if (symbol is IParameterSymbol)
            {
                return new XnlRenameTarget($"'{symbol.Name}' is given by the generated code and keeps its name.");
            }

            ISymbol definition = symbol is IMethodSymbol method && method.ReducedFrom != null ? method.ReducedFrom : symbol.OriginalDefinition;

            if (definition.Locations.Length == 0 || definition.Locations.Any(l => !l.IsInSource))
            {
                return new XnlRenameTarget($"'{symbol.Name}' is defined outside the solution.");
            }

            if (definition.Locations.Any(l => l.SourceTree?.FilePath?.EndsWith(GENERATED_SUFFIX, StringComparison.OrdinalIgnoreCase) == true))
            {
                return new XnlRenameTarget($"'{symbol.Name}' is generated: rename what it is generated from.");
            }

            return new XnlRenameTarget(symbol.Name, $"{Kind(definition)} '{definition.ToDisplayString()}'", definition, null, -1);
        }

        private static string Kind(ISymbol symbol)
        {
            switch (symbol.Kind)
            {
                case SymbolKind.Property:
                    return "property";

                case SymbolKind.Field:
                    return "field";

                case SymbolKind.Method:
                    return "method";

                case SymbolKind.Event:
                    return "event";

                case SymbolKind.NamedType:
                    return "type";

                default:
                    return "symbol";
            }
        }

        private static async Task<Solution> LocalAsync(Solution solution, TextDocument origin, XnlRenameTarget target,
            string newName, Func<Project, CancellationToken, Task<RoslynXnlCatalog>> catalogOf, CancellationToken token)
        {
            string content = (await origin.GetTextAsync(token).ConfigureAwait(false)).ToString();
            RoslynXnlCatalog catalog = await catalogOf(origin.Project, token).ConfigureAwait(false);

            if (catalog == null)
            {
                return null;
            }

            string viewName = Path.GetFileNameWithoutExtension(origin.FilePath);
            var spans = new List<int> { target.Declaration };

            spans.AddRange(Occurrences(content, target.Name, location =>
            {
                ISymbol symbol = RoslynXnlSymbols.At(catalog, viewName, location);

                return (symbol is ILocalSymbol || symbol is IRangeVariableSymbol)
                    && XnlLocations.DeclarationOf(content, target.Name, location.SpanStart) == target.Declaration;
            }));

            return Replace(solution, origin, content, spans, target.Name.Length, newName);
        }

        private static async Task<Solution> StylesAsync(Solution source, Solution target, XnlLocation selector, string newName,
            CancellationToken token, bool sheetsOnly = false)
        {
            foreach (TextDocument document in Documents(source, SHEET_EXTENSION).Concat(sheetsOnly
                ? Enumerable.Empty<TextDocument>()
                : Documents(source, VIEW_EXTENSION)))
            {
                string content = (await document.GetTextAsync(token).ConfigureAwait(false)).ToString();
                bool sheet = document.FilePath.EndsWith(SHEET_EXTENSION, StringComparison.OrdinalIgnoreCase);
                List<XnlLocation> found = sheet ? XnlUsages.InSheet(content, selector) : XnlUsages.In(content, selector);

                target = Replace(target, document, content, found.Select(f => f.SpanStart).ToList(), selector.Name.Length, newName);
            }

            return target;
        }

        private static Solution Replace(Solution solution, TextDocument document, string content, List<int> spans, int length,
            string newName)
        {
            if (spans.Count == 0)
            {
                return solution;
            }

            var changes = spans.Distinct().OrderBy(s => s).Select(s => new TextChange(new TextSpan(s, length), newName));
            SourceText text = SourceText.From(content).WithChanges(changes);

            return solution.WithAdditionalDocumentText(document.Id, text);
        }

        private static IEnumerable<TextDocument> Documents(Solution solution, string extension)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Project project in solution.Projects)
            {
                foreach (TextDocument document in project.AdditionalDocuments)
                {
                    if (document.FilePath != null && document.FilePath.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                        && seen.Add(document.FilePath))
                    {
                        yield return document;
                    }
                }
            }
        }

        private static async Task<ISymbol> RealAsync(Solution solution, ISymbol symbol, CancellationToken token)
        {
            string id = DocumentationCommentId.CreateDeclarationId(symbol);
            string assembly = symbol.ContainingAssembly?.Name;

            if (id == null || assembly == null)
            {
                return null;
            }

            foreach (Project project in solution.Projects.Where(p => p.AssemblyName == assembly))
            {
                Compilation compilation = await project.GetCompilationAsync(token).ConfigureAwait(false);
                ISymbol found = compilation == null ? null : DocumentationCommentId.GetFirstSymbolForDeclarationId(id, compilation);

                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static string KeyOf(ISymbol symbol)
        {
            if (symbol == null || symbol is ILocalSymbol || symbol is IRangeVariableSymbol || symbol is IParameterSymbol)
            {
                return null;
            }

            ISymbol definition = symbol is IMethodSymbol method && method.ReducedFrom != null ? method.ReducedFrom : symbol.OriginalDefinition;

            return DocumentationCommentId.CreateDeclarationId(definition);
        }

        private static XnlLocation Selector(XnlLocationKind kind, string name) => new XnlLocation(kind, name, null, 0, 0, null);
    }
}
