using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xns
{
    internal static class XnsClassificationsTypes
    {
        public const string ClassName = nameof(XnsClassName);
        public const string StyleName = nameof(XnsStyleName);
        public const string StyleValue = nameof(XnsStyleValue);

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(ClassName)]
        public static ClassificationTypeDefinition XnsClassName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(StyleName)]
        public static ClassificationTypeDefinition XnsStyleName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(StyleValue)]
        public static ClassificationTypeDefinition XnsStyleValue = null;
    }
}
