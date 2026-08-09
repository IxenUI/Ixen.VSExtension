using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.PROPERTY_VALUE)]
    [Name(XnlClassificationsTypes.PROPERTY_VALUE)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlPropertyValueFormatDefinition : ClassificationFormatDefinition
    {
        public XnlPropertyValueFormatDefinition()
        {
            DisplayName = "Element param value";
            ForegroundColor = Colors.Brown;
        }
    }
}
