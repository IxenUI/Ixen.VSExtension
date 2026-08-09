using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xns.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnsClassificationsTypes.COMMENT)]
    [Name(XnsClassificationsTypes.COMMENT)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnsCommentFormatDefinition : ClassificationFormatDefinition
    {
        public XnsCommentFormatDefinition()
        {
            DisplayName = "Comment";
            ForegroundColor = Colors.Green;
        }
    }
}
