using Microsoft.VisualStudio.Text.Classification;
using Microsoft.VisualStudio.Utilities;
using System.ComponentModel.Composition;
using System.Windows.Media;

namespace Ixen.VSExtension.Classification.Xns.Formats
{
    [Export(typeof(EditorFormatDefinition))]
    [ClassificationType(ClassificationTypeNames = XnsClassificationsTypes.ClassIdentifier)]
    [Name(XnsClassificationsTypes.ClassIdentifier)]
    [UserVisible(true)]
    [Order(Before = Priority.Default)]
    internal sealed class XnsClassIdentifierFormatDefinition : ClassificationFormatDefinition
    {
        public XnsClassIdentifierFormatDefinition()
        {
            DisplayName = "Class identifier";
            ForegroundColor = Colors.Crimson;
            IsBold = true;
        }
    }
}
