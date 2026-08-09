using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xns.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnsClassificationsTypes.CLASS_NAME)]
    [Name(XnsClassificationsTypes.CLASS_NAME)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnlClassNameFormatDefinition : ClassificationFormatDefinition
    {
        public XnlClassNameFormatDefinition()
        {
            DisplayName = "Class name";
            ForegroundColor = Colors.Crimson;
            IsBold = true;
        }
    }
}
