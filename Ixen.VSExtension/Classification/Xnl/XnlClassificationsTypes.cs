using EnvDTE;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xnl
{
    internal static class XnlClassificationsTypes
    {
        public const string Comment = nameof(XnlComment);
        public const string ElementName = nameof(XnlElementName);
        public const string ElementTypeName = nameof(XnlElementTypeName);
        public const string PropertyName = nameof(XnlPropertyName);
        public const string PropertyValue = nameof(XnlPropertyValue);
        public const string PropertyValueDelimiter = nameof(XnlPropertyValueDelimiter);

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(Comment)]
        public static ClassificationTypeDefinition XnlComment = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(ElementName)]
        public static ClassificationTypeDefinition XnlElementName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(ElementTypeName)]
        public static ClassificationTypeDefinition XnlElementTypeName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(PropertyName)]
        public static ClassificationTypeDefinition XnlPropertyName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(PropertyValue)]
        public static ClassificationTypeDefinition XnlPropertyValue = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(PropertyValueDelimiter)]
        public static ClassificationTypeDefinition XnlPropertyValueDelimiter = null;
    }
}
