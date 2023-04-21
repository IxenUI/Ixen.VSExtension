using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.ElementName)]
    [Name(XnlClassificationsTypes.ElementName)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlElementNameFormatDefinition : ClassificationFormatDefinition
    {
        public XnlElementNameFormatDefinition()
        {
            DisplayName = "Element name";
            ForegroundColor = Colors.SaddleBrown;
        }
    }
}
