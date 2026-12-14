using EnvDTE;
using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;

namespace Ixen.VSExtension.Classification.Xnl
{
    internal static class XnlClassificationsTypes
    {
        public const string COMMENT = nameof(XnlComment);
        public const string ELEMENT_NAME = nameof(XnlElementName);
        public const string ELEMENT_TYPE_NAME = nameof(XnlElementTypeName);
        public const string PROPERTY_NAME = nameof(XnlPropertyName);
        public const string PROPERTY_VALUE = nameof(XnlPropertyValue);
        public const string PROPERTY_VALUE_DELIMITER = nameof(XnlPropertyValueDelimiter);
        public const string CODE_REGION = nameof(XnlCodeRegion);
        public const string BINDING_DELIMITER = nameof(XnlBindingDelimiter);

        public const string STANDARD_STRING = "string";
        public const string STANDARD_KEYWORD = "keyword";
        public const string STANDARD_NUMBER = "number";
        public const string STANDARD_IDENTIFIER = "identifier";
        public const string ROSLYN_METHOD = "method name";

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(BINDING_DELIMITER)]
        public static ClassificationTypeDefinition XnlBindingDelimiter = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(COMMENT)]
        public static ClassificationTypeDefinition XnlComment = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(ELEMENT_NAME)]
        public static ClassificationTypeDefinition XnlElementName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(ELEMENT_TYPE_NAME)]
        public static ClassificationTypeDefinition XnlElementTypeName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(PROPERTY_NAME)]
        public static ClassificationTypeDefinition XnlPropertyName = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(PROPERTY_VALUE)]
        public static ClassificationTypeDefinition XnlPropertyValue = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(PROPERTY_VALUE_DELIMITER)]
        public static ClassificationTypeDefinition XnlPropertyValueDelimiter = null;

        [Export(typeof(ClassificationTypeDefinition))]
        [Name(CODE_REGION)]
        public static ClassificationTypeDefinition XnlCodeRegion = null;
    }
}
