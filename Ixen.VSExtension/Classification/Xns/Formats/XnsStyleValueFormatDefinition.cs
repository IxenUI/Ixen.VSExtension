using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xns.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnsClassificationsTypes.STYLE_VALUE)]
    [Name(XnsClassificationsTypes.STYLE_VALUE)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnsStyleValueFormatDefinition : ClassificationFormatDefinition
    {
        public XnsStyleValueFormatDefinition()
        {
            DisplayName = "Style value";
            ForegroundColor = Colors.DodgerBlue;
        }
    }
}
