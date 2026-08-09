using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.PROPERTY_NAME)]
    [Name(XnlClassificationsTypes.PROPERTY_NAME)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlPropertyNameFormatDefinition : ClassificationFormatDefinition
    {
        public XnlPropertyNameFormatDefinition()
        {
            DisplayName = "Element param name";
            ForegroundColor = Colors.Blue;
        }
    }
}
