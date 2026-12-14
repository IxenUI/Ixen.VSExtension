using Ixen.Core.Language.Base;
using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    internal static class RoslynXnlDiagnostics
    {
        private const string SHADOW_CLASS = "__IxenXnlCheck";
        private const string VALUE = "__value";
        private const string EACH_PROPERTY = "each";
        private const string KEY_PROPERTY = "key";

        private sealed class Checked
        {
            internal XnlBindingSite Site;
            internal int BodyStart;
            internal int End;
            internal readonly List<int> Starts = new List<int>();
            internal readonly List<List<int>> Origins = new List<List<int>>();
        }

        internal static List<LanguageError> Check(RoslynXnlCatalog catalog, string viewName, string content,
            ICollection<string> views)
        {
            content = content ?? string.Empty;

            var source = new XnlSource(content);
            XnlNode root = source.Nodify();
            var errors = new List<LanguageError>(source.Diagnostics);

            if (catalog == null || errors.Any(e => e.Severity == LanguageErrorSeverity.Error))
            {
                return errors;
            }

            List<XnlBindingSite> sites = XnlBindingSites.In(content, root);
            var bound = new HashSet<XnlNodeParameter>(sites.Select(s => s.Parameter));
            var whole = new HashSet<XnlNodeParameter>(sites.Where(s => s.Whole).Select(s => s.Parameter));

            CheckNodes(catalog, root, views, bound, whole, errors);
            CheckBindings(catalog, viewName, sites, errors);

            return Distinct(errors);
        }

        private static void CheckNodes(RoslynXnlCatalog catalog, XnlNode node, ICollection<string> views,
            HashSet<XnlNodeParameter> bound, HashSet<XnlNodeParameter> whole, List<LanguageError> errors)
        {
            if (!node.IsCode)
            {
                CheckNode(catalog, node, views, bound, whole, errors);
            }

            foreach (XnlNode child in node.Children)
            {
                CheckNodes(catalog, child, views, bound, whole, errors);
            }
        }

        private static void CheckNode(RoslynXnlCatalog catalog, XnlNode node, ICollection<string> views,
            HashSet<XnlNodeParameter> bound, HashSet<XnlNodeParameter> whole, List<LanguageError> errors)
        {
            INamedTypeSymbol type = catalog.TypeOf(node.Type);

            if (type == null)
            {
                if (!views.Contains(node.Type))
                {
                    errors.Add(new LanguageError(LanguageErrorCode.INVALID_ELEMENT_TYPE,
                        $"'{node.Type}' is neither an element nor a component this project can see.",
                        node.TypeIndex, node.Type.Length));
                }

                return;
            }

            foreach (XnlNodeParameter parameter in node.Properties)
            {
                if (string.IsNullOrEmpty(parameter.Name)
                    || XnlTypes.UniversalProperties.Contains(parameter.Name)
                    || parameter.Name == EACH_PROPERTY
                    || parameter.Name == KEY_PROPERTY)
                {
                    continue;
                }

                ISymbol member = catalog.MemberOf(node.Type, parameter.Name);

                if (member == null)
                {
                    errors.Add(new LanguageError(LanguageErrorCode.INVALID_PROPERTY,
                        $"'{parameter.Name}' does not map to a usable property or event on '{type.Name}': "
                            + (XnlStyleHint.For(parameter.Name) ?? "it has no public settable property or event of that name."),
                        parameter.NameIndex, parameter.Name.Length));
                    continue;
                }

                if (member is IEventSymbol && !whole.Contains(parameter))
                {
                    errors.Add(new LanguageError(LanguageErrorCode.INVALID_PROPERTY_VALUE,
                        $"'{parameter.Name}' is an event, so its value must be a single binding expression such as \"{{OnClick()}}\".",
                        parameter.ValueIndex, parameter.Value?.Length ?? 0));
                    continue;
                }

                if (member is IPropertySymbol property && !bound.Contains(parameter) && parameter.Value != null)
                {
                    string problem = LiteralProblem(property.Type, parameter.Value.Replace("{{", "{").Replace("}}", "}"));

                    if (problem != null)
                    {
                        errors.Add(new LanguageError(LanguageErrorCode.INVALID_PROPERTY_VALUE,
                            $"'{parameter.Value}' cannot be assigned to '{parameter.Name}': {problem}",
                            parameter.ValueIndex, parameter.Value.Length));
                    }
                }
            }
        }

        private static string LiteralProblem(ITypeSymbol type, string value)
        {
            ITypeSymbol target = type;

            if (target is INamedTypeSymbol named && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                if (string.IsNullOrEmpty(value))
                {
                    return null;
                }

                target = named.TypeArguments[0];
            }

            if (target.TypeKind == TypeKind.Enum)
            {
                string[] members = target.GetMembers().OfType<IFieldSymbol>().Where(f => f.IsConst).Select(f => f.Name).ToArray();

                return XnlLiterals.Problem(XnlLiteralKind.Enumeration, value, members, target.Name);
            }

            return XnlLiterals.Problem(KindOf(target.SpecialType), value, null, target.Name);
        }

        private static XnlLiteralKind KindOf(SpecialType type)
        {
            switch (type)
            {
                case SpecialType.System_String:
                case SpecialType.System_Object:
                    return XnlLiteralKind.Text;

                case SpecialType.System_Boolean:
                    return XnlLiteralKind.Boolean;

                case SpecialType.System_Char:
                    return XnlLiteralKind.Character;

                case SpecialType.System_Byte:
                case SpecialType.System_SByte:
                case SpecialType.System_Int16:
                case SpecialType.System_UInt16:
                case SpecialType.System_Int32:
                case SpecialType.System_UInt32:
                case SpecialType.System_Int64:
                case SpecialType.System_UInt64:
                    return XnlLiteralKind.Integral;

                case SpecialType.System_Single:
                case SpecialType.System_Double:
                    return XnlLiteralKind.Floating;

                case SpecialType.System_Decimal:
                    return XnlLiteralKind.Decimal;

                default:
                    return XnlLiteralKind.Unsupported;
            }
        }

        private static void CheckBindings(RoslynXnlCatalog catalog, string viewName, List<XnlBindingSite> sites,
            List<LanguageError> errors)
        {
            if (sites.Count == 0)
            {
                return;
            }

            INamedTypeSymbol model = catalog.ModelOf(viewName);

            if (model == null)
            {
                foreach (XnlBindingSite site in sites)
                {
                    errors.Add(new LanguageError(LanguageErrorCode.INVALID_PROPERTY_VALUE,
                        "this binds to a component, but no single component uses this view.",
                        site.Start, site.Expression.Length));
                }

                return;
            }

            Func<string, string> qualifier = RoslynXnlBindings.Qualifier(model);
            var sb = new StringBuilder();
            var all = new List<Checked>();

            sb.Append("using Ixen.Core;\nusing Ixen.Core.Visual;\nnamespace Ixen.Views\n{\ninternal static class ")
                .Append(SHADOW_CLASS)
                .Append("\n{\n");

            for (int i = 0; i < sites.Count; i++)
            {
                all.Add(Write(sb, catalog, model, qualifier, sites[i], i));
            }

            sb.Append("}\n}\n");

            Compilation compilation = catalog.Compilation;
            var options = compilation.SyntaxTrees.FirstOrDefault()?.Options as CSharpParseOptions ?? CSharpParseOptions.Default;
            SyntaxTree tree = CSharpSyntaxTree.ParseText(sb.ToString(), options);
            SemanticModel semantic = compilation.AddSyntaxTrees(tree).GetSemanticModel(tree);

            foreach (Diagnostic diagnostic in semantic.GetDiagnostics())
            {
                if (diagnostic.Severity != DiagnosticSeverity.Error)
                {
                    continue;
                }

                LanguageError error = Map(diagnostic, all);

                if (error != null)
                {
                    errors.Add(error);
                }
            }
        }

        private static Checked Write(StringBuilder sb, RoslynXnlCatalog catalog, INamedTypeSymbol model,
            Func<string, string> qualifier, XnlBindingSite site, int index)
        {
            var result = new Checked { Site = site };
            string typeName = site.Node.Type;
            string name = site.Parameter.Name;
            bool isClass = name == XnlTypes.CLASS_PROPERTY;
            ISymbol member = isClass ? null : catalog.MemberOf(typeName, name);
            ITypeSymbol args = member is IEventSymbol ? catalog.EventArgsOf(typeName, name) : null;

            sb.Append("internal static void Check").Append(index).Append('(')
                .Append(RoslynXnlBindings.Global(model)).Append(" model");

            if (args != null)
            {
                sb.Append(", object sender, ").Append(RoslynXnlBindings.Global(args)).Append(" e");
            }

            sb.Append(")\n{\n");

            int blocks = 0;

            foreach (string line in site.Scopes)
            {
                sb.Append(XnlExpressions.Qualify(line, qualifier)).Append('\n');

                if (line.EndsWith(XnlScopes.BLOCK, StringComparison.Ordinal))
                {
                    blocks++;
                }
            }

            result.BodyStart = sb.Length;

            if (member is IEventSymbol)
            {
                Expression(sb, result, qualifier);
                sb.Append(";\n");
            }
            else if (member is IPropertySymbol property && site.TwoWay)
            {
                sb.Append(RoslynXnlBindings.Global(property.Type)).Append(' ').Append(VALUE).Append(" = ");
                Expression(sb, result, qualifier);
                sb.Append(";\n");
                Expression(sb, result, qualifier);
                sb.Append(" = ").Append(VALUE).Append(";\n");
            }
            else if (member is IPropertySymbol wholeProperty && site.Whole)
            {
                sb.Append(RoslynXnlBindings.Global(wholeProperty.Type)).Append(' ').Append(VALUE).Append(" = ");
                Expression(sb, result, qualifier);
                sb.Append(";\n");
            }
            else if (isClass && site.Whole)
            {
                sb.Append("string ").Append(VALUE).Append(" = ");
                Expression(sb, result, qualifier);
                sb.Append(";\n");
            }
            else
            {
                sb.Append("_ = ");
                Expression(sb, result, qualifier);
                sb.Append(";\n");
            }

            sb.Append('}', blocks + 1).Append('\n');
            result.End = sb.Length;

            return result;
        }

        private static void Expression(StringBuilder sb, Checked result, Func<string, string> qualifier)
        {
            var origins = new List<int>();
            string qualified = XnlExpressions.Qualify(result.Site.Expression, qualifier, origins);

            result.Starts.Add(sb.Length);
            result.Origins.Add(origins);
            sb.Append(qualified);
        }

        private static LanguageError Map(Diagnostic diagnostic, List<Checked> all)
        {
            int start = diagnostic.Location.SourceSpan.Start;
            int end = Math.Max(diagnostic.Location.SourceSpan.End, start + 1);
            Checked owner = all.FirstOrDefault(c => start >= c.BodyStart && start < c.End);

            if (owner == null || owner.Starts.Count == 0)
            {
                return null;
            }

            int chosen = 0;

            for (int i = 0; i < owner.Starts.Count; i++)
            {
                int from = owner.Starts[i];
                int to = from + owner.Origins[i].Count;

                if (start < to && from < end)
                {
                    chosen = i;
                    break;
                }
            }

            List<int> origins = owner.Origins[chosen];

            if (origins.Count == 0)
            {
                return null;
            }

            int rangeStart = owner.Starts[chosen];
            int a = Math.Max(start, rangeStart) - rangeStart;
            int b = Math.Min(end, rangeStart + origins.Count) - rangeStart;

            if (b <= a)
            {
                a = 0;
                b = origins.Count;
            }

            int first = origins[a];
            int last = origins[b - 1] + 1;

            return new LanguageError(diagnostic.Id, diagnostic.GetMessage(CultureInfo.CurrentUICulture),
                owner.Site.Start + first, Math.Max(1, last - first));
        }

        private static List<LanguageError> Distinct(List<LanguageError> errors)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<LanguageError>();

            foreach (LanguageError error in errors)
            {
                if (seen.Add(error.Index + ":" + error.Length + ":" + error.Message))
                {
                    result.Add(error);
                }
            }

            return result;
        }
    }
}
