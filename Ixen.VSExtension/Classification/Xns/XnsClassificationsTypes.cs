using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Xml;

namespace Ixen.VSExtension.Classification.Xns
{
    internal static class XnsClassificationsTypes
    {
        public const string CLASS_NAME = nameof(XnsClassName);
        public const string COMMENT = nameof(XnsComment);
        public const string STYLE_NAME = nameof(XnsStyleName);
        public const string STYLE_VALUE = nameof(XnsStyleValue);

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(CLASS_NAME)]
        public static ClassificationTypeDefinition XnsClassName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(COMMENT)]
        public static ClassificationTypeDefinition XnsComment = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(STYLE_NAME)]
        public static ClassificationTypeDefinition XnsStyleName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(STYLE_VALUE)]
        public static ClassificationTypeDefinition XnsStyleValue = null;
    }
}
