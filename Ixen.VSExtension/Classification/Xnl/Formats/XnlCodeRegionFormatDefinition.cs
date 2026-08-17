using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.CODE_REGION)]
    [Name(XnlClassificationsTypes.CODE_REGION)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlCodeRegionFormatDefinition : ClassificationFormatDefinition
    {
        public XnlCodeRegionFormatDefinition()
        {
            DisplayName = "Code region";
            ForegroundColor = Colors.MediumVioletRed;
        }
    }
}
