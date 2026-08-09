using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.PROPERTY_VALUE_DELIMITER)]
    [Name(XnlClassificationsTypes.PROPERTY_VALUE_DELIMITER)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlPropertyValueDelimiterFormatDefinition : ClassificationFormatDefinition
    {
        public XnlPropertyValueDelimiterFormatDefinition()
        {
            DisplayName = "Element param value delimiter";
            ForegroundColor = Colors.Brown;
        }
    }
}
