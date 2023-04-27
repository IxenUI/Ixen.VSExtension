using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xnl.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnlClassificationsTypes.Comment)]
    [Name(XnlClassificationsTypes.Comment)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlCommentFormatDefinition : ClassificationFormatDefinition
    {
        public XnlCommentFormatDefinition()
        {
            DisplayName = "Comment";
            ForegroundColor = Colors.Green;
        }
    }
}
