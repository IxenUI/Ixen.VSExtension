using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    internal static class XnsClassificationsTypes
    {
        public const string ClassIdentifier = nameof(XnsClassIdentifier);
        public const string StyleName = nameof(XnsStyleName);
        public const string StyleValue = nameof(XnsStyleValue);

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(ClassIdentifier)]
        public static ClassificationTypeDefinition XnsClassIdentifier = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(StyleName)]
        public static ClassificationTypeDefinition XnsStyleName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(StyleValue)]
        public static ClassificationTypeDefinition XnsStyleValue = null;
    }
}
