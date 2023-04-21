using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.ElementTypeName)]
    [Name(XnlClassificationsTypes.ElementTypeName)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlElementTypeNameFormatDefinition : ClassificationFormatDefinition
    {
        public XnlElementTypeNameFormatDefinition()
        {
            DisplayName = "Element type name";
            ForegroundColor = Colors.Teal;
        }
    }
}
