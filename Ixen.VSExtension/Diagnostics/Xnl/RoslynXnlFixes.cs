using Ixen.Core.Language.Base;
using Ixen.Core.Language.Xnl;
using Ixen.VSExtension.Completion.Xnl;
using System.Collections.Generic;
using System.Linq;

namespace Ixen.VSExtension.Diagnostics.Xnl
{
    internal static class RoslynXnlFixes
    {
        private static readonly string[] NAME_ERRORS = { "CS0103", "CS1061", "CS0117" };

        internal static IReadOnlyList<string> For(RoslynXnlCatalog catalog, string viewName, string content,
            LanguageError error, ICollection<string> views)
        {
            if (catalog == null || content == null || error.Index < 0 || error.Index + error.Length > content.Length
                || error.Length == 0)
            {
                return new string[0];
            }

            string word = content.Substring(error.Index, error.Length);

            switch (error.Code)
            {
                case LanguageErrorCode.INVALID_ELEMENT_TYPE:
                    return XnlSuggestions.Closest(word, catalog.ElementTypes.Concat(views));

                case LanguageErrorCode.INVALID_PROPERTY:
                    XnlLocation location = XnlLocations.At(content, error.Index);

                    return location.Kind == XnlLocationKind.PropertyName
                        ? XnlSuggestions.Closest(word, catalog.PropertiesOf(location.TypeName))
                        : new string[0];

                case LanguageErrorCode.INVALID_PROPERTY_VALUE:
                    XnlCompletionContext value = XnlCompletions.Locate(content, error.Index + error.Length);

                    return value.Kind == XnlCompletionKind.PropertyValue && value.SpanStart == error.Index
                        ? XnlSuggestions.Closest(word.Trim(), catalog.ValuesOf(value.TypeName, value.PropertyName))
                        : new string[0];
            }

            if (!NAME_ERRORS.Contains(error.Code))
            {
                return new string[0];
            }

            XnlCompletionContext located = XnlCompletions.Locate(content, error.Index + error.Length);

            if (located.Kind != XnlCompletionKind.Binding || located.SpanStart != error.Index)
            {
                return new string[0];
            }

            return XnlSuggestions.Closest(word, RoslynXnlBindings.Complete(catalog, viewName, located));
        }
    }
}
