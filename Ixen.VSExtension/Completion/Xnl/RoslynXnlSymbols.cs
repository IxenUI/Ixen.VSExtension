using Ixen.Core.Language.Xnl;
using Microsoft.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;

namespace Ixen.VSExtension.Completion.Xnl
{
    internal static class RoslynXnlSymbols
    {
        private static readonly SymbolDisplayFormat FORMAT = new SymbolDisplayFormat(
            typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
            genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
            memberOptions: SymbolDisplayMemberOptions.IncludeType | SymbolDisplayMemberOptions.IncludeParameters
                | SymbolDisplayMemberOptions.IncludeContainingType | SymbolDisplayMemberOptions.IncludeRef,
            delegateStyle: SymbolDisplayDelegateStyle.NameAndSignature,
            parameterOptions: SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName
                | SymbolDisplayParameterOptions.IncludeDefaultValue | SymbolDisplayParameterOptions.IncludeParamsRefOut,
            propertyStyle: SymbolDisplayPropertyStyle.ShowReadWriteDescriptor,
            localOptions: SymbolDisplayLocalOptions.IncludeType,
            kindOptions: SymbolDisplayKindOptions.IncludeMemberKeyword | SymbolDisplayKindOptions.IncludeTypeKeyword,
            miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes
                | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

        private static readonly Regex SUMMARY = new Regex("<summary>(.*?)</summary>", RegexOptions.Singleline);
        private static readonly Regex TAG = new Regex("<[^>]*cref=\"\\w:([^\"]*)\"[^>]*/>|<[^>]+>");
        private static readonly Regex SPACES = new Regex("\\s+");

        internal static ISymbol At(RoslynXnlCatalog catalog, string viewName, XnlLocation location)
        {
            switch (location.Kind)
            {
                case XnlLocationKind.ElementType:
                    return catalog.TypeOf(location.Name);

                case XnlLocationKind.PropertyName:
                    return catalog.MemberOf(location.TypeName, location.Name);

                case XnlLocationKind.Binding:
                    return RoslynXnlBindings.SymbolAt(catalog, viewName, location.Binding);

                default:
                    return null;
            }
        }

        internal static string Describe(ISymbol symbol)
        {
            var sb = new StringBuilder();

            if (symbol.Kind == SymbolKind.Local || symbol.Kind == SymbolKind.RangeVariable)
            {
                sb.Append("(local variable) ");
            }
            else if (symbol.Kind == SymbolKind.Parameter)
            {
                sb.Append("(parameter) ");
            }

            if (symbol is INamedTypeSymbol named)
            {
                sb.Append(named.TypeKind.ToString().ToLowerInvariant()).Append(' ').Append(named.ToDisplayString());
            }
            else
            {
                sb.Append(symbol.ToDisplayString(FORMAT));
            }

            if (symbol is INamedTypeSymbol type && type.BaseType != null
                && type.BaseType.SpecialType != SpecialType.System_Object && type.TypeKind == TypeKind.Class)
            {
                sb.Append(" : ").Append(type.BaseType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat));
            }

            string summary = Summary(symbol.GetDocumentationCommentXml());

            if (summary != null)
            {
                sb.Append('\n').Append(summary);
            }

            return sb.ToString();
        }

        internal static string Summary(string xml)
        {
            if (string.IsNullOrEmpty(xml))
            {
                return null;
            }

            Match match = SUMMARY.Match(xml);

            if (!match.Success)
            {
                return null;
            }

            string text = TAG.Replace(match.Groups[1].Value, m => m.Groups[1].Success ? Last(m.Groups[1].Value) : string.Empty);
            text = SPACES.Replace(text, " ").Trim();

            return text.Length == 0 ? null : text;
        }

        private static string Last(string name)
        {
            int dot = name.LastIndexOf('.');

            return dot < 0 ? name : name.Substring(dot + 1);
        }
    }
}
